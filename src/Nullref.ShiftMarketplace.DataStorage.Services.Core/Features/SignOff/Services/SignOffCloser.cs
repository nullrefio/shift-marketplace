using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Services;

/// <summary>Signs off the hours nobody confirmed (not a service the API calls; the lifecycle job does).</summary>
public interface ISignOffCloser
{
    /// <summary>Signs off, as scheduled, every worked shift whose check-out is older than <see cref="SignOffRules.AutoSignAfterHours"/> hours. Returns how many.</summary>
    Task<int> AutoSign();
}

[ScopedLifetime]
public class SignOffCloser : ServiceBase, ISignOffCloser
{
    private readonly ITimesheetPushService _timesheetPush;
    private readonly IAuditRecorder _audit;

    public SignOffCloser(IServiceConfiguration serviceConfiguration, ITimesheetPushService timesheetPush, IAuditRecorder audit) : base(serviceConfiguration)
    {
        _timesheetPush = timesheetPush.ThrowIfArgumentNull();
        _audit = audit.ThrowIfArgumentNull();
    }

    public async Task<int> AutoSign()
    {
        var now = _dateService.CurrentDate;
        var cutoff = now.AddHours(-SignOffRules.AutoSignAfterHours);
        var bookings = await _context.Booking
            .Include(x => x.Shift)
            .Where(x => x.Status == BookingStatusConstants.Completed && x.SignedOffTimestamp == null && x.CheckOutTimestamp != null && x.CheckOutTimestamp <= cutoff)
            .OrderBy(x => x.CheckOutTimestamp)
            .Take(500)
            .ToListAsync();

        foreach (var booking in bookings)
        {
            booking.SignedOffTimestamp = now;
            booking.SignedOffAutomatically = true;
            if (booking.WorkerSource == WorkerSourceConstants.Agency && !await _context.TimesheetPush.AnyAsync(x => x.BookingId == booking.Id))
                _timesheetPush.Enqueue(booking.Id);
            await _context.SaveChangesAsync();
            await _audit.Record(new AuditEntry("AutoSignOffBooking", "Booking", booking.Id, booking.Shift.FacilityId,
                $"Hours signed off automatically, {SignOffRules.AutoSignAfterHours} hours after check-out with no answer from the facility"));
        }

        return bookings.Count;
    }
}
