using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Models;

/// <summary>One step of a facility's escalation plan.</summary>
[ReadOnly(true)]
public class EscalationStepModel : AbstractValidatableModel, IModel
{
    [Required]
    public int Position { get; internal set; }

    [Required]
    [EnumDataType(typeof(EscalationActionConstants))]
    public EscalationActionConstants Action { get; internal set; }

    /// <summary>Due this long after the shift is posted; null for no such trigger.</summary>
    public int? MinutesAfterPost { get; internal set; }

    /// <summary>Due once the shift starts within this long; null for no such trigger.</summary>
    public int? MinutesBeforeStart { get; internal set; }

    /// <summary>Percent for widening the radius, dollars for an incentive.</summary>
    [Required]
    public decimal Amount { get; internal set; }
}

/// <summary>A facility's escalation plan. A facility that never saved one is shown the suggested plan, switched off.</summary>
[ReadOnly(true)]
public class EscalationPolicyModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid FacilityId { get; internal set; }

    [Required]
    public bool IsEnabled { get; internal set; }

    /// <summary>The most an incentive on one shift may reach, in dollars.</summary>
    [Required]
    public decimal IncentiveCap { get; internal set; }

    [Required]
    public List<EscalationStepModel> Steps { get; internal set; } = [];
}

public class SaveEscalationStepModel : IValidatableObject, IModel
{
    [Required]
    [EnumDataType(typeof(EscalationActionConstants))]
    public EscalationActionConstants Action { get; set; }

    [Range(0, 60 * 24 * 30)]
    public int? MinutesAfterPost { get; set; }

    [Range(0, 60 * 24 * 30)]
    public int? MinutesBeforeStart { get; set; }

    [Range(0, 1000)]
    public decimal Amount { get; set; }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}

public class SaveEscalationPolicyModel : IValidatableObject, IModel
{
    [Required]
    public bool IsEnabled { get; set; }

    [Range(0, 1000)]
    public decimal IncentiveCap { get; set; }

    /// <summary>The steps in the order they run. Each action may appear once.</summary>
    [Required]
    [MaxLength(10)]
    public List<SaveEscalationStepModel> Steps { get; set; } = [];

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (Steps.Any(x => x.Action == EscalationActionConstants.Unknown))
            yield return new ValidationResult("Choose what each step does.", [nameof(Steps)]);
        if (Steps.GroupBy(x => x.Action).Any(x => x.Count() > 1))
            yield return new ValidationResult("Each action can appear once in a plan.", [nameof(Steps)]);
        if (Steps.Any(x => x.MinutesAfterPost is null && x.MinutesBeforeStart is null))
            yield return new ValidationResult("Say when each step runs: after posting, before the start, or both.", [nameof(Steps)]);
        if (Steps.Any(x => x.Action == EscalationActionConstants.WidenRadius && x.Amount is <= 0 or > 200))
            yield return new ValidationResult("Widen the radius by between 1 and 200 percent.", [nameof(Steps)]);
        if (Steps.Any(x => x.Action == EscalationActionConstants.AddIncentive && x.Amount <= 0))
            yield return new ValidationResult("An incentive step needs an amount.", [nameof(Steps)]);
        if (IsEnabled && Steps.Count == 0)
            yield return new ValidationResult("Add at least one step before turning the plan on.", [nameof(Steps)]);
    }
}

/// <summary>One line of a shift's escalation timeline: posted, a step that ran or is planned, or filled.</summary>
[ReadOnly(true)]
public class EscalationTimelineItemModel : AbstractValidatableModel, IModel
{
    /// <summary>"posted", "step" or "filled".</summary>
    [Required, MaxLength(10)]
    public string Kind { get; internal set; } = string.Empty;

    /// <summary>The step's action, for a step.</summary>
    [EnumDataType(typeof(EscalationActionConstants))]
    public EscalationActionConstants? Action { get; internal set; }

    [Required, MaxLength(100)]
    public string Label { get; internal set; } = string.Empty;

    [MaxLength(DbEntity.ShiftEscalationEvent.MaxLengthValues.Summary)]
    public string? Detail { get; internal set; }

    /// <summary>When it happened, or when a planned step is due.</summary>
    public DateTime? At { get; internal set; }

    /// <summary>True once it happened; false for a step still to come.</summary>
    [Required]
    public bool Done { get; internal set; }

    /// <summary>How many clinicians the step reached.</summary>
    public int? AudienceCount { get; internal set; }
}

/// <summary>A shift's escalation timeline (posted → favourites → pool → agency → incentive → filled).</summary>
[ReadOnly(true)]
public class ShiftEscalationModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ShiftId { get; internal set; }

    /// <summary>True when the shift's facility runs an escalation plan.</summary>
    [Required]
    public bool IsEnabled { get; internal set; }

    [Required]
    public List<EscalationTimelineItemModel> Items { get; internal set; } = [];
}
