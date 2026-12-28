namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A step of the escalation plan that was applied to a shift. One row per shift and action, enforced by a unique
/// index, so a second run of the job (or two at once) cannot apply a step twice.
/// </summary>
public class ShiftEscalationEvent : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Summary = 300;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "ShiftEscalationEventAction", columnIndex: 0, isUnique: true)]
    public Guid ShiftId { get; set; }

    [Required, EnumConstraint(typeof(EscalationActionConstants))]
    [Indexed(name: "ShiftEscalationEventAction", columnIndex: 1, isUnique: true)]
    public EscalationActionConstants Action { get; set; }

    /// <summary>The step's position when it was applied, so the timeline reads in plan order.</summary>
    [Required]
    public int Position { get; set; }

    [Required]
    public DateTime AppliedTimestamp { get; set; }

    /// <summary>How many clinicians the step reached (offers sent), or how many people were alerted.</summary>
    [Required]
    public int AudienceCount { get; set; }

    /// <summary>What the step did, in plain words, e.g. "Added $50 an hour, now $50".</summary>
    [Required, MaxLength(MaxLengthValues.Summary)]
    public string Summary { get; set; } = string.Empty;

    /// <summary>True when written by the seed to show a plan already under way; no messages went out for it.</summary>
    [Required]
    public bool IsHistory { get; set; }

    // Navigation properties
    public virtual Shift Shift { get; set; }
}
