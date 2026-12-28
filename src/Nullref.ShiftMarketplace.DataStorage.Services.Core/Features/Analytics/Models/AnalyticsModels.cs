using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;

/// <summary>
/// What every analytics endpoint takes: a period in facility-local dates, an optional facility (a facility user always gets their own),
/// and, where the endpoint cuts its numbers, how to cut them.
/// </summary>
public class AnalyticsFilterModel : IValidatableObject, IModel
{
    public const int MaxDays = 400;

    [Required]
    public LocalDate From { get; set; }

    [Required]
    public LocalDate To { get; set; }

    public Guid? FacilityId { get; set; }

    [EnumDataType(typeof(AnalyticsGroupByConstants))]
    public AnalyticsGroupByConstants? GroupBy { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (To < From)
            yield return new ValidationResult("The end date is before the start date.", [nameof(To)]);
        else if (Period.Between(From, To, PeriodUnits.Days).Days > MaxDays)
            yield return new ValidationResult($"A report covers at most {MaxDays} days.", [nameof(To)]);
    }
}

/// <summary>Money and volume for one cut of the data (one month, one facility, ...). Pay cost and margin are null unless the caller may see them.</summary>
[ReadOnly(true)]
public class FinancialRowModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(100)]
    public string Key { get; internal set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Label { get; internal set; } = string.Empty;

    /// <summary>Shifts that were worked (completed).</summary>
    [Required]
    public int ShiftsWorked { get; internal set; }

    [Required]
    public decimal BilledHours { get; internal set; }

    /// <summary>Bill rate times billed hours, plus incentive, cancellation fees and platform fees.</summary>
    [Required]
    public decimal Revenue { get; internal set; }

    /// <summary>Pay rate times billed hours, plus incentive. Null for a caller without margin access.</summary>
    public decimal? PayCost { get; internal set; }

    public decimal? GrossMargin { get; internal set; }

    public decimal? MarginPercent { get; internal set; }

    /// <summary>Incentive passed through to clinicians: in revenue and pay cost, not in margin.</summary>
    [Required]
    public decimal IncentiveSpend { get; internal set; }

    [Required]
    public decimal CancellationFeeRevenue { get; internal set; }

    [Required]
    public decimal PlatformFees { get; internal set; }

    /// <summary>Billed hours worked by the facility's own float pool; the rest of <c>BilledHours</c> is the agency's.</summary>
    [Required]
    public decimal FloatPoolHours { get; internal set; }

    /// <summary>Bill rate times scheduled hours of shifts that ended unfilled, or that the facility cancelled because they were not filled.</summary>
    [Required]
    public decimal MissedRevenue { get; internal set; }

    [Required]
    public int MissedShifts { get; internal set; }
}

[ReadOnly(true)]
public class FinancialReportModel : AbstractValidatableModel, IModel
{
    [Required]
    public FinancialRowModel Totals { get; internal set; } = new();

    [Required]
    public List<FinancialRowModel> Rows { get; internal set; } = [];
}

[ReadOnly(true)]
public class FillRateRowModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(100)]
    public string Key { get; internal set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Label { get; internal set; } = string.Empty;

    [Required]
    public int Posted { get; internal set; }

    [Required]
    public int Open { get; internal set; }

    [Required]
    public int Filled { get; internal set; }

    [Required]
    public int Completed { get; internal set; }

    [Required]
    public int Unfilled { get; internal set; }

    [Required]
    public int Cancelled { get; internal set; }

    /// <summary>Filled over filled plus unfilled; null while nothing has settled.</summary>
    public decimal? FillRatePercent { get; internal set; }
}

[ReadOnly(true)]
public class FillRateReportModel : AbstractValidatableModel, IModel
{
    [Required]
    public FillRateRowModel Totals { get; internal set; } = new();

    [Required]
    public List<FillRateRowModel> Rows { get; internal set; } = [];
}

[ReadOnly(true)]
public class HistogramBucketModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(50)]
    public string Label { get; internal set; } = string.Empty;

    [Required]
    public decimal FromHours { get; internal set; }

    public decimal? ToHours { get; internal set; }

    [Required]
    public int Count { get; internal set; }
}

[ReadOnly(true)]
public class TimeToFillDistributionModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(100)]
    public string Key { get; internal set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Label { get; internal set; } = string.Empty;

    /// <summary>Shifts that were booked.</summary>
    [Required]
    public int Count { get; internal set; }

    public decimal? MedianHours { get; internal set; }

    public decimal? P75Hours { get; internal set; }

    public decimal? P90Hours { get; internal set; }

    [Required]
    public List<HistogramBucketModel> Histogram { get; internal set; } = [];
}

[ReadOnly(true)]
public class TimeToFillReportModel : AbstractValidatableModel, IModel
{
    [Required]
    public TimeToFillDistributionModel Overall { get; internal set; } = new();

    [Required]
    public List<TimeToFillDistributionModel> ByLeadTime { get; internal set; } = [];

    [Required]
    public List<TimeToFillDistributionModel> ByShiftType { get; internal set; } = [];
}

[ReadOnly(true)]
public class IncentiveArmModel : AbstractValidatableModel, IModel
{
    [Required]
    public int Shifts { get; internal set; }

    [Required]
    public int Filled { get; internal set; }

    public decimal? FillRatePercent { get; internal set; }

    public decimal? MedianHoursToFill { get; internal set; }
}

[ReadOnly(true)]
public class IncentiveEffectRowModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(100)]
    public string Key { get; internal set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Label { get; internal set; } = string.Empty;

    [Required, EnumDataType(typeof(LeadTimeBucketConstants))]
    public LeadTimeBucketConstants LeadTime { get; internal set; }

    [Required]
    public IncentiveArmModel WithIncentive { get; internal set; } = new();

    [Required]
    public IncentiveArmModel WithoutIncentive { get; internal set; } = new();
}

[ReadOnly(true)]
public class IncentiveEffectReportModel : AbstractValidatableModel, IModel
{
    /// <summary>Per lead-time bucket, all disciplines and shift types together.</summary>
    [Required]
    public List<IncentiveEffectRowModel> Overall { get; internal set; } = [];

    /// <summary>Per group (discipline or shift type) and lead-time bucket.</summary>
    [Required]
    public List<IncentiveEffectRowModel> Rows { get; internal set; } = [];
}

[ReadOnly(true)]
public class ReliabilityRowModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(100)]
    public string Key { get; internal set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Label { get; internal set; } = string.Empty;

    /// <summary>Bookings that came due: worked, no-show or cancelled by the clinician.</summary>
    [Required]
    public int Bookings { get; internal set; }

    [Required]
    public int NoShows { get; internal set; }

    public decimal? NoShowPercent { get; internal set; }

    [Required]
    public int LateCancels { get; internal set; }

    public decimal? LateCancelPercent { get; internal set; }

    [Required]
    public int LateCheckIns { get; internal set; }

    public decimal? LateCheckInPercent { get; internal set; }

    /// <summary>Bill rate times scheduled hours of the shifts a no-show left unworked.</summary>
    [Required]
    public decimal RevenueLostToNoShows { get; internal set; }
}

[ReadOnly(true)]
public class ReliabilityReportModel : AbstractValidatableModel, IModel
{
    [Required]
    public ReliabilityRowModel Totals { get; internal set; } = new();

    [Required]
    public List<ReliabilityRowModel> Rows { get; internal set; } = [];
}

[ReadOnly(true)]
public class UnmetDemandCellModel : AbstractValidatableModel, IModel
{
    [Required, EnumDataType(typeof(UnitTypeConstants))]
    public UnitTypeConstants UnitType { get; internal set; }

    [Required, EnumDataType(typeof(DayOfWeekConstants))]
    public DayOfWeekConstants DayOfWeek { get; internal set; }

    [Required, EnumDataType(typeof(ShiftTypeConstants))]
    public ShiftTypeConstants ShiftType { get; internal set; }

    [Required]
    public int Unfilled { get; internal set; }

    [Required]
    public decimal MissedRevenue { get; internal set; }
}

[ReadOnly(true)]
public class UnmetDemandReportModel : AbstractValidatableModel, IModel
{
    [Required]
    public List<UnmetDemandCellModel> Cells { get; internal set; } = [];

    [Required]
    public int TotalUnfilled { get; internal set; }

    [Required]
    public decimal TotalMissedRevenue { get; internal set; }
}

[ReadOnly(true)]
public class ThinShiftModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ShiftId { get; internal set; }

    [Required, MaxLength(200)]
    public string FacilityName { get; internal set; } = string.Empty;

    [Required, EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; internal set; }

    [Required]
    public LocalDateTime Start { get; internal set; }

    [Required]
    public int EligibleCount { get; internal set; }
}

[ReadOnly(true)]
public class SupplyDepthBucketModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(50)]
    public string Label { get; internal set; } = string.Empty;

    [Required]
    public int Shifts { get; internal set; }

    [Required]
    public int Filled { get; internal set; }

    public decimal? FillRatePercent { get; internal set; }
}

[ReadOnly(true)]
public class SupplyDepthReportModel : AbstractValidatableModel, IModel
{
    /// <summary>A shift with fewer eligible clinicians than this is thin.</summary>
    [Required]
    public int Threshold { get; internal set; }

    /// <summary>Open future shifts checked right now.</summary>
    [Required]
    public int OpenShiftsChecked { get; internal set; }

    /// <summary>Open future shifts with fewer than <see cref="Threshold"/> eligible clinicians, thinnest first.</summary>
    [Required]
    public List<ThinShiftModel> Thin { get; internal set; } = [];

    /// <summary>Shifts in the period by how many clinicians could take them when they were posted, with the fill rate of each group.</summary>
    [Required]
    public List<SupplyDepthBucketModel> History { get; internal set; } = [];
}

[ReadOnly(true)]
public class OfferFunnelRowModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(100)]
    public string Key { get; internal set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Label { get; internal set; } = string.Empty;

    /// <summary>Clinician and shift pairs a shift offer was sent for.</summary>
    [Required]
    public int Offered { get; internal set; }

    /// <summary>Opened the shift (acting on an offer counts as having looked).</summary>
    [Required]
    public int Viewed { get; internal set; }

    /// <summary>Claimed or requested.</summary>
    [Required]
    public int Acted { get; internal set; }

    [Required]
    public int Booked { get; internal set; }

    [Required]
    public int Worked { get; internal set; }
}

[ReadOnly(true)]
public class OfferFunnelReportModel : AbstractValidatableModel, IModel
{
    [Required]
    public OfferFunnelRowModel Totals { get; internal set; } = new();

    [Required]
    public List<OfferFunnelRowModel> Rows { get; internal set; } = [];
}

[ReadOnly(true)]
public class ClinicianPoolRowModel : AbstractValidatableModel, IModel
{
    [Required, MaxLength(100)]
    public string Key { get; internal set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Label { get; internal set; } = string.Empty;

    /// <summary>Active clinicians on the books.</summary>
    [Required]
    public int Clinicians { get; internal set; }

    /// <summary>Worked at least one shift in the 30 days up to the end date.</summary>
    [Required]
    public int Active { get; internal set; }

    /// <summary>Active, and their first ever shift fell in those 30 days.</summary>
    [Required]
    public int New { get; internal set; }

    /// <summary>Worked in the 90 days before those 30, but not in them.</summary>
    [Required]
    public int Lapsed { get; internal set; }

    /// <summary>Hours worked over the hours clinicians said they are available (24 a week when they have not said, at most 40), over those 30 days.</summary>
    public decimal? UtilisationPercent { get; internal set; }

    /// <summary>Share of the shifts worked in the period that went to a clinician who had worked at that facility before.</summary>
    public decimal? RepeatPercent { get; internal set; }
}

[ReadOnly(true)]
public class ClinicianPoolReportModel : AbstractValidatableModel, IModel
{
    [Required]
    public ClinicianPoolRowModel Totals { get; internal set; } = new();

    [Required]
    public List<ClinicianPoolRowModel> Rows { get; internal set; } = [];
}

[ReadOnly(true)]
public class EscalationFillRowModel : AbstractValidatableModel, IModel
{
    /// <summary>The step the shift was filled after, or "None" for a shift filled before any step had run.</summary>
    [Required, MaxLength(30)]
    public string Key { get; internal set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Label { get; internal set; } = string.Empty;

    [Required]
    public int Filled { get; internal set; }

    /// <summary>Share of the filled shifts that had a plan running, in percent.</summary>
    [Required]
    public decimal Percent { get; internal set; }
}

/// <summary>At which step of the escalation plan shifts were filled. Only shifts at facilities whose plan ran count.</summary>
[ReadOnly(true)]
public class EscalationFillReportModel : AbstractValidatableModel, IModel
{
    [Required]
    public int FilledTotal { get; internal set; }

    [Required]
    public List<EscalationFillRowModel> Rows { get; internal set; } = [];
}
