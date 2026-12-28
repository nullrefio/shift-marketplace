using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Reliability.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftOffer.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

/// <summary>
/// The shift lifecycle sweep: reminders before a shift, the eligibility re-check 24 hours before it, no-shows,
/// shifts that start with nobody booked, and the Timesheets queue. Every 15 minutes. Each pass is idempotent: it only touches rows
/// whose marker (reminder sent, re-check done, status) says the work is outstanding.
/// </summary>
/// <remarks>
/// A booking that fails its 24-hour re-check is <b>not cancelled automatically</b>: the clinician and the facility are told
/// (<c>EligibilityLost</c>) and a person decides, because cancelling on a data glitch would strand a facility the day before a shift.
/// That is a deliberate reading of the plan's "again 24 hours before the shift" and is recorded as a decision in AGENTS.md.
/// </remarks>
public class ShiftLifecycleJob : RecurringJobBase
{
    public const int ReminderHoursBeforeStart = 3;
    public const int RecheckHoursBeforeStart = 24;
    public const int NoShowAfterStartMinutes = 60;

    private readonly IEligibilityService _eligibility;
    private readonly INotificationService _notifications;
    private readonly IReliabilityService _reliability;
    private readonly ITimesheetPushService _timesheetPush;
    private readonly ISignOffCloser _signOffCloser;

    public ShiftLifecycleJob(
        IServiceConfiguration serviceConfiguration,
        IEligibilityService eligibility,
        INotificationService notifications,
        IReliabilityService reliability,
        ITimesheetPushService timesheetPush,
        ISignOffCloser signOffCloser)
        : base(serviceConfiguration)
    {
        _eligibility = eligibility.ThrowIfArgumentNull();
        _notifications = notifications.ThrowIfArgumentNull();
        _reliability = reliability.ThrowIfArgumentNull();
        _timesheetPush = timesheetPush.ThrowIfArgumentNull();
        _signOffCloser = signOffCloser.ThrowIfArgumentNull();
    }

    /// <summary>Every 15 minutes, UTC.</summary>
    public override string CronExpression => "0 */15 * * * *";

    public override async Task Process()
    {
        await SendReminders();
        await RecheckEligibility();
        await MarkNoShows();
        await MarkUnfilled();
        await AutoSignOff();
        await _timesheetPush.ProcessPending();
    }

    /// <summary>Hours the facility has not confirmed 48 hours after check-out are confirmed as scheduled, with an audit event (step 39).</summary>
    private async Task AutoSignOff()
    {
        try
        {
            await _signOffCloser.AutoSign();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The automatic sign-off sweep failed");
        }
    }

    private async Task SendReminders()
    {
        var now = _dateService.CurrentDate;
        var until = now.AddHours(ReminderHoursBeforeStart);
        var bookings = await _context.Booking
            .Include(x => x.Clinician)
            .Include(x => x.Shift).ThenInclude(x => x.Facility)
            .Include(x => x.Shift).ThenInclude(x => x.FacilityUnit)
            .Where(x => x.Status == BookingStatusConstants.Confirmed && x.ReminderSentTimestamp == null && x.Shift.StartTimestamp > now && x.Shift.StartTimestamp <= until)
            .ToListAsync();

        var oriented = await Orientation.Completed(_context, bookings.Select(x => (x.ClinicianId, x.Shift.FacilityId)).Distinct().ToList());
        foreach (var booking in bookings)
        {
            var arrival = ArrivalDetails.Describe(booking.Shift.FacilityUnit, booking.Shift.Facility, Orientation.Needs(booking.Status, booking.ClinicianId, booking.Shift.FacilityId, oriented));
            await _notifications.Send(NotificationTemplates.ToClinician(NotificationKindConstants.ShiftReminder, booking.Clinician, booking.Shift,
                "Your shift is coming up", $"{booking.Shift.Facility.Name}, {booking.Shift.FacilityUnit.Name}: {NotificationTemplates.When(booking.Shift)}.{arrival}"));
            booking.ReminderSentTimestamp = now;
        }

        await _context.SaveChangesAsync();
    }

    private async Task RecheckEligibility()
    {
        var now = _dateService.CurrentDate;
        var until = now.AddHours(RecheckHoursBeforeStart);
        var bookings = await _context.Booking
            .Include(x => x.Clinician)
            .Include(x => x.Shift).ThenInclude(x => x.Facility)
            .Include(x => x.Shift).ThenInclude(x => x.FacilityUnit)
            .Where(x => x.Status == BookingStatusConstants.Confirmed && x.EligibilityRecheckTimestamp == null && x.Shift.StartTimestamp > now && x.Shift.StartTimestamp <= until)
            .ToListAsync();

        foreach (var booking in bookings)
        {
            var result = (await _eligibility.EvaluateMany(booking.Shift, [booking.ClinicianId]))[booking.ClinicianId];
            booking.EligibilityRecheckTimestamp = now;
            if (result.IsEligible)
                continue;

            var reasons = string.Join(" ", result.Unmet.Select(x => x.Message));
            await _notifications.Send(NotificationTemplates.ToClinician(NotificationKindConstants.EligibilityLost, booking.Clinician, booking.Shift,
                "Your shift needs attention", $"A requirement for the shift on {NotificationTemplates.When(booking.Shift)} is no longer met: {reasons}"));

            var recipients = await _context.FacilityUser.AsNoTracking().Where(x => x.FacilityId == booking.Shift.FacilityId && x.AppUser.IsActive)
                .Select(x => new { x.AppUserId, x.AppUser.DisplayName, x.AppUser.Email }).ToListAsync();
            foreach (var recipient in recipients)
                await _notifications.Send(new NotificationRequest(NotificationKindConstants.EligibilityLost, null, recipient.AppUserId, booking.ShiftId, recipient.DisplayName, recipient.Email,
                    "A booked clinician needs review", $"The clinician booked for {NotificationTemplates.When(booking.Shift)} no longer meets a requirement; the agency will follow up.", NotificationTemplates.Fields(booking.Shift)));
        }

        await _context.SaveChangesAsync();
    }

    private async Task MarkNoShows()
    {
        var now = _dateService.CurrentDate;
        var cutoff = now.AddMinutes(-NoShowAfterStartMinutes);
        var bookings = await _context.Booking
            .Include(x => x.Shift)
            .Where(x => x.Status == BookingStatusConstants.Confirmed && x.Shift.StartTimestamp <= cutoff)
            .ToListAsync();

        foreach (var booking in bookings)
        {
            booking.Status = BookingStatusConstants.NoShow;
            // Nobody worked it, so it ends as Unfilled (the plan reserves NoShow for the booking and Unfilled for the shift).
            booking.Shift.Status = ShiftStatusConstants.Unfilled;
            _context.AddItem(new DbEntity.ReliabilityEvent { ClinicianId = booking.ClinicianId, BookingId = booking.Id, Kind = ReliabilityEventConstants.NoShow, OccurredTimestamp = now });
        }

        await _context.SaveChangesAsync();
        foreach (var clinicianId in bookings.Select(x => x.ClinicianId).Distinct())
            await _reliability.Recalculate(clinicianId);
    }

    private async Task MarkUnfilled()
    {
        var now = _dateService.CurrentDate;
        var shifts = await _context.Shift.Where(x => x.Status == ShiftStatusConstants.Open && x.StartTimestamp <= now).ToListAsync();
        if (shifts.Count == 0)
            return;

        var ids = shifts.Select(x => x.Id).ToList();
        var pending = await _context.ShiftRequest.Where(x => ids.Contains(x.ShiftId) && x.Status == ShiftRequestStatusConstants.Pending).ToListAsync();
        foreach (var request in pending)
        {
            request.Status = ShiftRequestStatusConstants.Declined;
            request.DecidedTimestamp = now;
        }

        foreach (var shift in shifts)
            shift.Status = ShiftStatusConstants.Unfilled;

        await _context.SaveChangesAsync();
    }
}
