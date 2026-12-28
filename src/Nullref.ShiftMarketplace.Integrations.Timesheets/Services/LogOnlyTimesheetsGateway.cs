namespace Nullref.ShiftMarketplace.Integrations.Timesheets.Services;

/// <summary>
/// The stand-in: Timesheets has no endpoint made for marketplace bookings, so this writes the push to the log and reports it
/// as sent with a synthetic id. Replace it (moving <c>[ScopedLifetime]</c>) when Timesheets has one.
/// </summary>
[ScopedLifetime]
public sealed class LogOnlyTimesheetsGateway : ITimesheetsGateway
{
    private readonly ILogger _logger;

    public LogOnlyTimesheetsGateway(ILoggerFactory loggerFactory)
    {
        _logger = loggerFactory.ThrowIfArgumentNull().CreateLogger<LogOnlyTimesheetsGateway>();
    }

    public Task<TimesheetsPushResult> Push(TimesheetsPushRequest request)
    {
        _logger.LogInformation(
            "Timesheets push (log only) booking {BookingId}: {Facility} {Start:o} to {End:o}, pay {Pay}, bill {Bill}, incentive {Incentive}, fee {Fee}",
            request.BookingId, request.FacilityName, request.StartUtc, request.EndUtc, request.PayRate, request.BillRate, request.IncentiveAmount, request.CancellationFeeAmount);
        return Task.FromResult(new TimesheetsPushResult(true, "log-" + request.BookingId.ToString("N"), null));
    }
}
