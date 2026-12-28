using System.ComponentModel.DataAnnotations;
using System.Reflection;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;

/// <summary>One shift as the calculators see it: plain values, no entities, so each rule can be tested on a hand-built list.</summary>
public sealed record ShiftFact
{
    public Guid ShiftId { get; init; }
    public Guid FacilityId { get; init; }
    public string FacilityName { get; init; } = string.Empty;
    public Guid FacilityUnitId { get; init; }
    public string UnitName { get; init; } = string.Empty;
    public DisciplineConstants Discipline { get; init; }
    public UnitTypeConstants UnitType { get; init; }
    public ShiftTypeConstants ShiftType { get; init; }

    /// <summary>The shift's start as a date in the facility's own zone.</summary>
    public LocalDate LocalDate { get; init; }

    public DateTime StartUtc { get; init; }
    public DateTime EndUtc { get; init; }
    public int UnpaidBreakMinutes { get; init; }
    public decimal BillRate { get; init; }
    public decimal PayRate { get; init; }
    public decimal IncentiveAmount { get; init; }
    public ShiftStatusConstants Status { get; init; }
    public CancellationReasonConstants? CancellationReason { get; init; }
    public DateTime? PostedUtc { get; init; }
    public DateTime? FilledUtc { get; init; }
    public int? EligibleCountAtPost { get; init; }

    /// <summary>Fees the facility paid for cancelling bookings on this shift.</summary>
    public decimal CancellationFees { get; init; }

    /// <summary>Agency, or the facility's own float pool. A pool shift has no bill or pay rate here (P7).</summary>
    public WorkerSourceConstants WorkerSource { get; init; } = WorkerSourceConstants.Agency;

    public bool IsFloatPool => WorkerSource == WorkerSourceConstants.FacilityFloatPool;

    /// <summary>Platform fee for float pool hours (P8): the facility's fee per hour times the hours of a worked pool shift.</summary>
    public decimal PlatformFee { get; init; }

    /// <summary>Hours the facility signed off, once sign-off exists (step 39); null bills the scheduled hours.</summary>
    public decimal? SignedOffHours { get; init; }

    public DayOfWeekConstants DayOfWeek => (DayOfWeekConstants)(int)LocalDate.DayOfWeek;

    /// <summary>Scheduled hours less the unpaid break.</summary>
    public decimal ScheduledHours => Math.Max(0m, (decimal)(EndUtc - StartUtc).TotalHours - UnpaidBreakMinutes / 60m);

    /// <summary>Hours that are billed and paid: signed off if known, otherwise scheduled (P2).</summary>
    public decimal BilledHours => SignedOffHours ?? ScheduledHours;

    /// <summary>Scheduled hours with no break taken off (P3 prices missed revenue on these).</summary>
    public decimal GrossHours => (decimal)(EndUtc - StartUtc).TotalHours;

    public bool WasWorked => Status == ShiftStatusConstants.Completed;

    public bool IsFilled => Status is ShiftStatusConstants.Filled or ShiftStatusConstants.InProgress or ShiftStatusConstants.Completed;

    /// <summary>Ended with nobody working it, or the facility gave up on it because nobody took it (P3).</summary>
    public bool IsMissed => Status == ShiftStatusConstants.Unfilled
        || (Status == ShiftStatusConstants.Cancelled && CancellationReason == CancellationReasonConstants.Unfilled);

    public LeadTimeBucketConstants? LeadTime => PostedUtc is null ? null : LeadTimes.Of(StartUtc - PostedUtc.Value);

    public decimal? HoursToFill => PostedUtc is null || FilledUtc is null ? null : Math.Max(0m, (decimal)(FilledUtc.Value - PostedUtc.Value).TotalHours);
}

/// <summary>One booking, for reliability, the offer funnel and the clinician pool.</summary>
public sealed record BookingFact
{
    public Guid BookingId { get; init; }
    public Guid ShiftId { get; init; }
    public Guid ClinicianId { get; init; }
    public string ClinicianName { get; init; } = string.Empty;
    public DisciplineConstants Discipline { get; init; }
    public Guid FacilityId { get; init; }
    public string FacilityName { get; init; } = string.Empty;
    public BookingStatusConstants Status { get; init; }
    public DateTime ShiftStartUtc { get; init; }
    public DateTime ShiftEndUtc { get; init; }
    public int UnpaidBreakMinutes { get; init; }
    public decimal BillRate { get; init; }
    public DateTime? CheckInUtc { get; init; }
    public DateTime? CancelledUtc { get; init; }
    public int ClinicianCancelWindowHours { get; init; }
    public int LateCheckInGraceMinutes { get; init; }

    public bool IsLateCancel => Status == BookingStatusConstants.CancelledByClinician
        && CancelledUtc is { } cancelled && (ShiftStartUtc - cancelled).TotalHours <= ClinicianCancelWindowHours;

    public bool IsLateCheckIn => Status == BookingStatusConstants.Completed
        && CheckInUtc is { } checkIn && checkIn > ShiftStartUtc.AddMinutes(LateCheckInGraceMinutes);

    public decimal GrossHours => (decimal)(ShiftEndUtc - ShiftStartUtc).TotalHours;
}

public static class LeadTimes
{
    public static LeadTimeBucketConstants Of(TimeSpan lead)
        => lead.TotalHours < 24 ? LeadTimeBucketConstants.UnderOneDay
            : lead.TotalDays < 3 ? LeadTimeBucketConstants.OneToThreeDays
            : lead.TotalDays < 7 ? LeadTimeBucketConstants.ThreeToSevenDays
            : LeadTimeBucketConstants.OverSevenDays;
}

/// <summary>Shared helpers: enum labels, rounding, percentiles.</summary>
public static class AnalyticsMath
{
    public static string Label(Enum value)
        => value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();

    public static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static decimal? Percent(int part, int whole)
        => whole == 0 ? null : Math.Round(100m * part / whole, 1, MidpointRounding.AwayFromZero);

    public static decimal? Percent(decimal part, decimal whole)
        => whole == 0 ? null : Math.Round(100m * part / whole, 1, MidpointRounding.AwayFromZero);

    /// <summary>Linear-interpolated percentile (0-1) of the values; null for an empty list.</summary>
    public static decimal? Percentile(IReadOnlyCollection<decimal> values, double p)
    {
        if (values.Count == 0)
            return null;
        var sorted = values.OrderBy(x => x).ToArray();
        var position = p * (sorted.Length - 1);
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);
        var value = sorted[lower] + (sorted[upper] - sorted[lower]) * (decimal)(position - lower);
        return Math.Round(value, 1, MidpointRounding.AwayFromZero);
    }
}

/// <summary>Turns a cut name into the key, label and sort order of a fact's group.</summary>
public static class AnalyticsGrouping
{
    public static (string Key, string Label, int Order) Of(ShiftFact fact, AnalyticsGroupByConstants by) => by switch
    {
        AnalyticsGroupByConstants.Month => ($"{fact.LocalDate.Year:0000}-{fact.LocalDate.Month:00}", $"{System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(fact.LocalDate.Month)} {fact.LocalDate.Year}", fact.LocalDate.Year * 100 + fact.LocalDate.Month),
        AnalyticsGroupByConstants.Facility => (fact.FacilityId.ToString(), fact.FacilityName, 0),
        AnalyticsGroupByConstants.Discipline => (fact.Discipline.ToString(), AnalyticsMath.Label(fact.Discipline), (int)fact.Discipline),
        AnalyticsGroupByConstants.UnitType => (fact.UnitType.ToString(), AnalyticsMath.Label(fact.UnitType), (int)fact.UnitType),
        AnalyticsGroupByConstants.ShiftType => (fact.ShiftType.ToString(), AnalyticsMath.Label(fact.ShiftType), (int)fact.ShiftType),
        AnalyticsGroupByConstants.LeadTime => fact.LeadTime is { } lead
            ? (lead.ToString(), AnalyticsMath.Label(lead), (int)lead)
            : ("None", "Not posted", 99),
        _ => ("All", "All", 0),
    };

    public static List<(string Key, string Label, List<ShiftFact> Facts)> Group(IEnumerable<ShiftFact> facts, AnalyticsGroupByConstants? by)
    {
        var cut = by ?? AnalyticsGroupByConstants.Month;
        return facts
            .GroupBy(x => Of(x, cut))
            .OrderBy(g => g.Key.Order).ThenBy(g => g.Key.Label, StringComparer.Ordinal)
            .Select(g => (g.Key.Key, g.Key.Label, g.ToList()))
            .ToList();
    }
}
