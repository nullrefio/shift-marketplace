using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Models;

/// <summary>What a facility says its alternative costs per hour for a discipline, from an effective date (P4).</summary>
[ReadOnly(true)]
public class BaselineModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid BaselineId { get; internal set; }

    [Required]
    public Guid FacilityId { get; internal set; }

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; internal set; }

    [Required]
    [LocalDateRange]
    public LocalDate EffectiveFrom { get; internal set; }

    [Required]
    public decimal HourlyCost { get; internal set; }

    [Required]
    [MaxLength(DbEntity.FacilityCostBaseline.MaxLengthValues.Label)]
    public string Label { get; internal set; } = string.Empty;
}

/// <summary>Saving a baseline for a discipline and date replaces the one already there.</summary>
public class SaveBaselineModel : IValidatableObject, IModel
{
    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; set; }

    [Required]
    [LocalDateRange]
    public LocalDate EffectiveFrom { get; set; }

    [Required]
    [Range(0.01, 10000)]
    public decimal HourlyCost { get; set; }

    [Required]
    [MaxLength(DbEntity.FacilityCostBaseline.MaxLengthValues.Label)]
    [AutoTrim]
    public string Label { get; set; } = string.Empty;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Discipline == DisciplineConstants.Unknown)
            yield return new ValidationResult("Choose a discipline.", [nameof(Discipline)]);
        if (string.IsNullOrWhiteSpace(Label))
            yield return new ValidationResult("Say what this figure is, for example Agency rate.", [nameof(Label)]);
    }
}

/// <summary>A month's budget for one unit, or for the whole facility when <see cref="FacilityUnitId"/> is null.</summary>
[ReadOnly(true)]
public class BudgetModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid BudgetId { get; internal set; }

    [Required]
    public Guid FacilityId { get; internal set; }

    public Guid? FacilityUnitId { get; internal set; }

    public string? UnitName { get; internal set; }

    /// <summary>The first day of the month.</summary>
    [Required]
    public LocalDate Month { get; internal set; }

    [Required]
    public decimal Amount { get; internal set; }
}

public class SaveBudgetModel : IValidatableObject, IModel
{
    public Guid? FacilityUnitId { get; set; }

    /// <summary>Any day in the month; the budget is for that month.</summary>
    [Required]
    [LocalDateRange]
    public LocalDate Month { get; set; }

    [Required]
    [Range(0, 100000000)]
    public decimal Amount { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
        => [];
}

/// <summary>Savings against the facility's own baseline for a stretch of time. Savings is null when no baseline covers any worked hour.</summary>
[ReadOnly(true)]
public class SavingsPeriodModel : AbstractValidatableModel, IModel
{
    /// <summary>Month, Quarter or YearToDate.</summary>
    [Required]
    public string Period { get; internal set; } = string.Empty;

    [Required]
    public LocalDate From { get; internal set; }

    [Required]
    public LocalDate To { get; internal set; }

    [Required]
    public decimal BilledHours { get; internal set; }

    /// <summary>Hours of those worked by the facility's own float pool.</summary>
    [Required]
    public decimal FloatPoolHours { get; internal set; }

    /// <summary>What those pool hours would have cost at the agency baseline, less the platform fee. Leaves out the facility's own pay for its staff.</summary>
    public decimal? FloatPoolSavings { get; internal set; }

    /// <summary>What the facility paid for worked shifts: bill rate times hours, incentives and cancellation fees.</summary>
    [Required]
    public decimal Spend { get; internal set; }

    /// <summary>What the same hours would have cost at the baseline; only shifts with a baseline.</summary>
    public decimal? BaselineCost { get; internal set; }

    public decimal? Savings { get; internal set; }

    /// <summary>Worked shifts left out because their discipline had no baseline on that date.</summary>
    [Required]
    public int ShiftsWithoutBaseline { get; internal set; }
}

/// <summary>One line of the month's budget: a unit, or the whole facility.</summary>
[ReadOnly(true)]
public class BudgetLineModel : AbstractValidatableModel, IModel
{
    public Guid? FacilityUnitId { get; internal set; }

    [Required]
    public string Name { get; internal set; } = string.Empty;

    public decimal? Budget { get; internal set; }

    /// <summary>Worked so far this month.</summary>
    [Required]
    public decimal Worked { get; internal set; }

    /// <summary>Booked shifts still to come this month.</summary>
    [Required]
    public decimal Booked { get; internal set; }

    /// <summary>Posted shifts nobody has taken yet, at their bill rate.</summary>
    [Required]
    public decimal Open { get; internal set; }

    /// <summary>Worked plus booked plus open: where the month ends if every posted shift is filled.</summary>
    [Required]
    public decimal Projected { get; internal set; }

    public decimal? ProjectedPercentOfBudget { get; internal set; }

    [Required]
    public bool OverBudget { get; internal set; }
}

/// <summary>Everything the facility's Value page shows.</summary>
[ReadOnly(true)]
public class FacilityValueModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid FacilityId { get; internal set; }

    [Required]
    public string FacilityName { get; internal set; } = string.Empty;

    /// <summary>The facility-local date the figures are as of.</summary>
    [Required]
    public LocalDate AsOf { get; internal set; }

    [Required]
    public List<SavingsPeriodModel> Savings { get; internal set; } = [];

    /// <summary>Disciplines worked at this facility in the year that have no baseline entered. The page asks for them.</summary>
    [Required]
    public List<DisciplineConstants> DisciplinesWithoutBaseline { get; internal set; } = [];

    [Required]
    public List<BudgetLineModel> Budget { get; internal set; } = [];

    /// <summary>The quarter's fill rate, time to fill, favourites' share of hours and reliability.</summary>
    [Required]
    public FillRateRowModel FillRate { get; internal set; } = new();

    public decimal? MedianHoursToFill { get; internal set; }

    public decimal? FavouriteHoursPercent { get; internal set; }

    [Required]
    public ReliabilityRowModel Reliability { get; internal set; } = new();
}

/// <summary>The shift (or shifts) about to be posted, to check against the unit's monthly budget.</summary>
public class BudgetCheckFilterModel : IValidatableObject, IModel
{
    [Required]
    public Guid FacilityUnitId { get; set; }

    [Required]
    [EnumDataType(typeof(DisciplineConstants))]
    public DisciplineConstants Discipline { get; set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime Start { get; set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime End { get; set; }

    [Required]
    [Range(0, 240)]
    public int UnpaidBreakMinutes { get; set; }

    [Required]
    [Range(0, 10000)]
    public decimal IncentiveAmount { get; set; }

    /// <summary>How many identical shifts (a bulk post).</summary>
    [Required]
    [Range(1, 500)]
    public int Shifts { get; set; } = 1;

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (End <= Start)
            yield return new ValidationResult("The shift must end after it starts.", [nameof(End)]);
    }
}

/// <summary>The answer to a budget check. Never blocks: the caller shows it and posts anyway if it wants.</summary>
[ReadOnly(true)]
public class BudgetWarningModel : AbstractValidatableModel, IModel
{
    /// <summary>False when the unit has no budget for that month; there is nothing to warn about.</summary>
    [Required]
    public bool HasBudget { get; internal set; }

    [Required]
    public bool WouldExceed { get; internal set; }

    [Required]
    public string UnitName { get; internal set; } = string.Empty;

    [Required]
    public LocalDate Month { get; internal set; }

    public decimal? Budget { get; internal set; }

    /// <summary>Projected spend for the month before this post.</summary>
    [Required]
    public decimal Projected { get; internal set; }

    /// <summary>What this post adds.</summary>
    [Required]
    public decimal ThisPost { get; internal set; }

    [Required]
    public decimal After { get; internal set; }
}
