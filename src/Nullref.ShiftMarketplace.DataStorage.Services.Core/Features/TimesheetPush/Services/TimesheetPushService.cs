using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Models;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Services;

public interface ITimesheetPushService
{
    /// <summary>Adds a pending push row for a booking (not saved: the caller saves it together with the booking change). Idempotent per booking.</summary>
    void Enqueue(Guid bookingId);

    [QueryMethod]
    Task<PaginatedResponseModel<TimesheetPushModel, TimesheetPushFilterModel>> List(TimesheetPushFilterModel paging);

    /// <summary>Pushes every pending or failed row that still has attempts left. Never throws. Returns how many succeeded.</summary>
    Task<int> ProcessPending();
}

/// <summary>
/// The booking to Timesheets hand-off: queued in <c>timesheet_push</c>, pushed through <see cref="ITimesheetsGateway"/>,
/// retried until <see cref="MaxAttempts"/>. A failed push never undoes the shift it describes, and this project never calculates pay or
/// issues invoices: it hands over times, rates, a visible incentive line and any cancellation fee.
/// </summary>
[ScopedLifetime]
public class TimesheetPushService : ServiceBase, ITimesheetPushService
{
    public const int MaxAttempts = 5;

    private readonly ITimesheetsGateway _gateway;

    public TimesheetPushService(IServiceConfiguration serviceConfiguration, ITimesheetsGateway gateway)
        : base(serviceConfiguration)
    {
        _gateway = gateway.ThrowIfArgumentNull();
    }

    public void Enqueue(Guid bookingId)
    {
        if (_context.TimesheetPush.Local.Any(x => x.BookingId == bookingId))
            return;

        _context.AddItem(new DbEntity.TimesheetPush { BookingId = bookingId, Status = TimesheetPushStatusConstants.Pending });
    }

    public async Task<PaginatedResponseModel<TimesheetPushModel, TimesheetPushFilterModel>> List(TimesheetPushFilterModel paging)
    {
        paging.Validate();
        await RequirePermission(PermissionConstants.ReportView);

        return await _context.TimesheetPush.AsNoTracking()
            .Mapper(paging, x => x.ToModel())
            .ApplySort()
            .ToPagedModel(_context);
    }

    public async Task<int> ProcessPending()
    {
        try
        {
            var rows = await _context.TimesheetPush
                .Where(x => (x.Status == TimesheetPushStatusConstants.Pending || x.Status == TimesheetPushStatusConstants.Failed) && x.AttemptCount < MaxAttempts)
                .OrderBy(x => x.CreatedTimestamp)
                .Take(100)
                .ToListAsync();

            var succeeded = 0;
            foreach (var row in rows)
            {
                var booking = await _context.Booking.AsNoTracking()
                    .Include(x => x.Clinician)
                    .Include(x => x.Shift).ThenInclude(x => x.Facility)
                    .Include(x => x.Shift).ThenInclude(x => x.FacilityUnit)
                    .FirstAsync(x => x.Id == row.BookingId);

                var shift = booking.Shift;
                var result = await _gateway.Push(new TimesheetsPushRequest(
                    booking.Id, booking.Clinician.FirstName, booking.Clinician.LastName, booking.Clinician.Npi, booking.Clinician.Email,
                    shift.Facility.Name, shift.TimeZoneId, booking.AdjustedStartTimestamp ?? shift.StartTimestamp, booking.AdjustedEndTimestamp ?? shift.EndTimestamp, shift.UnpaidBreakMinutes,
                    shift.FacilityUnit.Name, shift.ShiftType, shift.PayRate, shift.BillRate, shift.IncentiveAmount, shift.IncentiveNote, booking.CancellationFeeAmount));

                row.AttemptCount++;
                row.LastAttemptTimestamp = _dateService.CurrentDate;
                row.Status = result.Succeeded ? TimesheetPushStatusConstants.Sent : TimesheetPushStatusConstants.Failed;
                row.ExternalId = result.ExternalId ?? row.ExternalId;
                row.LastError = result.Succeeded ? null : result.Error;
                if (result.Succeeded) succeeded++;
            }

            await _context.SaveChangesAsync();
            return succeeded;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Processing the Timesheets queue failed");
            return 0;
        }
    }
}
