namespace Nullref.ShiftMarketplace.Integrations.Timesheets;

/// <summary>What Timesheets needs to create a one-shift assignment for a completed booking (<c>docs/step-1-decisions.md</c>).</summary>
public sealed record TimesheetsPushRequest(
    Guid BookingId,
    string ClinicianFirstName,
    string ClinicianLastName,
    string? ClinicianNpi,
    string? ClinicianEmail,
    string FacilityName,
    string FacilityTimeZoneId,
    DateTime StartUtc,
    DateTime EndUtc,
    int UnpaidBreakMinutes,
    string? Unit,
    ShiftTypeConstants ShiftType,
    decimal PayRate,
    decimal BillRate,
    decimal IncentiveAmount,
    string? IncentiveNote,
    decimal CancellationFeeAmount);

public sealed record TimesheetsPushResult(bool Succeeded, string? ExternalId, string? Error);

/// <summary>
/// The hand-off of a completed booking. <b>Never throws</b>: a failed push is reported in the result and retried by the queue
/// (<c>timesheet_push</c>); it must never undo the shift it describes. The marketplace never calculates pay or issues invoices.
/// </summary>
public interface ITimesheetsGateway
{
    Task<TimesheetsPushResult> Push(TimesheetsPushRequest request);
}
