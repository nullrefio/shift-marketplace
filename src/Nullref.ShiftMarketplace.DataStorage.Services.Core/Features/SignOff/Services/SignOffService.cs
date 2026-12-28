using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Services;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Services;

public interface ISignOffService
{
    /// <summary>Worked shifts of the facilities the caller can see, oldest first: the ones waiting for their hours to be confirmed, or (signed true) the last 30 days of confirmed ones.</summary>
    [QueryMethod]
    Task<List<SignOffItemModel>> List(bool signed);

    /// <summary>Confirms the hours of a worked shift, as scheduled or adjusted, and releases it to Timesheets and instant pay.</summary>
    [CommandMethod("Approve")]
    Task<SignOffItemModel> Approve(Guid bookingId, SaveSignOffModel model);
}

/// <summary>
/// Facility sign-off of worked hours. Reading needs <c>ShiftView</c>, confirming needs <c>ShiftPost</c> (a viewer cannot).
/// A facility user only reaches their own facility's shifts; anyone else's booking is a 404. Confirming queues the booking for Timesheets and makes it
/// count for instant pay and for the billed hours in the reports; the 48 hour sweep (<see cref="SignOffCloser"/>) does the same when nobody acts.
/// </summary>
[ScopedLifetime]
public class SignOffService : ServiceBase, ISignOffService
{
    private const int RecentDays = 30;
    private const int MaxRows = 300;

    private readonly ITimesheetPushService _timesheetPush;

    public SignOffService(IServiceConfiguration serviceConfiguration, ITimesheetPushService timesheetPush) : base(serviceConfiguration)
    {
        _timesheetPush = timesheetPush.ThrowIfArgumentNull();
    }

    public async Task<List<SignOffItemModel>> List(bool signed)
    {
        await RequirePermission(PermissionConstants.ShiftView);
        var now = _dateService.CurrentDate;
        var visible = await VisibleShifts();

        var query = _context.Booking.AsNoTracking()
            .Include(x => x.Clinician)
            .Include(x => x.Shift).ThenInclude(x => x.Facility)
            .Include(x => x.Shift).ThenInclude(x => x.FacilityUnit)
            .Where(x => x.Status == BookingStatusConstants.Completed && visible.Any(s => s.Id == x.ShiftId));
        query = signed
            ? query.Where(x => x.SignedOffTimestamp != null && x.SignedOffTimestamp > now.AddDays(-RecentDays)).OrderByDescending(x => x.SignedOffTimestamp)
            : query.Where(x => x.SignedOffTimestamp == null).OrderBy(x => x.CheckOutTimestamp);

        return (await query.Take(MaxRows).ToListAsync()).Select(x => x.ToModel()).ToList();
    }

    public async Task<SignOffItemModel> Approve(Guid bookingId, SaveSignOffModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.ShiftPost);
        var visible = await VisibleShifts();

        var booking = await _context.Booking
            .Include(x => x.Clinician)
            .Include(x => x.Shift).ThenInclude(x => x.Facility)
            .Include(x => x.Shift).ThenInclude(x => x.FacilityUnit)
            .FirstOrDefaultAsync(x => x.Id == bookingId)
            .ThrowIfNotFoundAsync(nameof(_context.Booking));

        // Checked apart from the load: the visible-shifts query is no-tracking, and that would make the booking read-only here.
        if (!await visible.AnyAsync(x => x.Id == booking.ShiftId))
            throw new EntityNotFoundException(nameof(_context.Booking));
        if (booking.Status != BookingStatusConstants.Completed)
            throw new RequestValidationException(nameof(bookingId), "Only a shift that was worked can be signed off.");
        if (booking.SignedOffTimestamp is not null)
            throw new EntityExistsException(nameof(_context.Booking));

        var shift = booking.Shift;
        if (model.Start is not null && model.End is not null)
        {
            var zone = DateTimeZoneProviders.Tzdb[shift.TimeZoneId];
            var start = FacilityCalendar.ToInstant(model.Start.Value, zone).ToDateTimeUtc();
            var end = FacilityCalendar.ToInstant(model.End.Value, zone).ToDateTimeUtc();
            var slack = TimeSpan.FromHours(SignOffRules.MaxAdjustmentHours);
            if (start < shift.StartTimestamp - slack || end > shift.EndTimestamp + slack)
                throw new RequestValidationException(nameof(model.Start), $"The hours can move at most {SignOffRules.MaxAdjustmentHours} hours either side of the shift.");

            // Times that match the shift are not an adjustment.
            if (start != shift.StartTimestamp || end != shift.EndTimestamp)
            {
                booking.AdjustedStartTimestamp = start;
                booking.AdjustedEndTimestamp = end;
                booking.SignOffNote = model.Note;
            }
        }

        booking.SignedOffTimestamp = _dateService.CurrentDate;
        booking.SignedOffByUserId = caller.Id;
        booking.SignedOffAutomatically = false;
        await QueueForTimesheets(booking);
        await _context.SaveChangesAsync();
        return booking.ToModel();
    }

    internal async Task QueueForTimesheets(DbEntity.Booking booking)
    {
        // A float pool booking is paid by the facility, so it goes to no timesheet system.
        if (booking.WorkerSource == WorkerSourceConstants.Agency && !await _context.TimesheetPush.AnyAsync(x => x.BookingId == booking.Id))
            _timesheetPush.Enqueue(booking.Id);
    }
}
