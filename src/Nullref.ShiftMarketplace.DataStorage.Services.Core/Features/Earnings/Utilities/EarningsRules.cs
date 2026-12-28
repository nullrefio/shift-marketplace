using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Utilities;

/// <summary>One of a clinician's bookings with what its pay needs, as plain values.</summary>
public sealed record EarningInput(
    Guid BookingId, Guid ShiftId, string FacilityName, string UnitName, DisciplineConstants Discipline,
    DateTime StartUtc, DateTime EndUtc, int UnpaidBreakMinutes, decimal PayRate, decimal Incentive, string TimeZoneId,
    BookingStatusConstants BookingStatus, DateTime? SignedOffUtc, decimal AdvancedAmount);

/// <summary>
/// What a clinician is paid and how much of it can be taken early (decision P9). Pay is the pay rate times the hours worked
/// (scheduled hours less the unpaid break until the facility's sign-off carries hours, step 39) plus the shift's incentive. Pure.
/// </summary>
public static class EarningsRules
{
    /// <summary>The share of a signed-off shift's pay that can be taken early.</summary>
    public const decimal AdvanceLimitPercent = 70m;

    /// <summary>The flat fee for one advance, however many shifts it covers.</summary>
    public const decimal Fee = 2.99m;

    /// <summary>The smallest advance. Below this the fee eats too much of it.</summary>
    public const decimal MinimumAdvance = 10m;

    /// <summary>Days after a shift ends that regular payroll has paid it (stub TIMESHEETS-ADVANCE: this is where the payroll system's status would be read).</summary>
    public const int PayrollLagDays = 14;

    public static decimal Hours(EarningInput x)
        => Math.Max(0m, (decimal)(x.EndUtc - x.StartUtc).TotalHours - x.UnpaidBreakMinutes / 60m);

    public static decimal Pay(EarningInput x) => Math.Round(x.PayRate * Hours(x) + x.Incentive, 2, MidpointRounding.AwayFromZero);

    /// <summary>The most that can be advanced on a shift's pay: 70%, rounded down to the cent so the limit is never exceeded.</summary>
    public static decimal Limit(decimal pay) => Math.Floor(pay * AdvanceLimitPercent) / 100m;

    public static bool PaidByPayroll(EarningInput x, DateTime nowUtc) => x.EndUtc.AddDays(PayrollLagDays) <= nowUtc;

    public static EarningStatusConstants Status(EarningInput x, DateTime nowUtc)
    {
        if (x.BookingStatus != BookingStatusConstants.Completed)
            return EarningStatusConstants.Booked;
        if (PaidByPayroll(x, nowUtc))
            return EarningStatusConstants.Paid;
        if (x.AdvancedAmount > 0)
            return EarningStatusConstants.Advanced;
        return x.SignedOffUtc is null ? EarningStatusConstants.Worked : EarningStatusConstants.SignedOff;
    }

    /// <summary>Signed off, not yet advanced, not yet paid by payroll.</summary>
    public static bool CanAdvance(EarningInput x, DateTime nowUtc) => Status(x, nowUtc) == EarningStatusConstants.SignedOff;

    /// <summary>The Monday of the week the date is in.</summary>
    public static LocalDate WeekStart(LocalDate date) => date.PlusDays(-((int)date.DayOfWeek - 1));
}
