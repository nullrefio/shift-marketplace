namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// One step of a facility's escalation plan. It is due once <see cref="MinutesAfterPost"/> have passed since the shift was posted, or the shift
/// is within <see cref="MinutesBeforeStart"/> of starting, whichever comes first. A plan uses each action once, which is also what keeps a
/// step from being applied to a shift twice.
/// </summary>
public class FacilityEscalationStep : AuditableEntityBase
{
    /// <summary>This entity has no string columns; the struct is here so every entity declares one (standards.md section 3).</summary>
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "FacilityEscalationStepAction", columnIndex: 0, isUnique: true)]
    public Guid FacilityId { get; set; }

    /// <summary>Order within the plan, from 1.</summary>
    [Required]
    public int Position { get; set; }

    [Required, EnumConstraint(typeof(EscalationActionConstants))]
    [Indexed(name: "FacilityEscalationStepAction", columnIndex: 1, isUnique: true)]
    public EscalationActionConstants Action { get; set; }

    /// <summary>Due this many minutes after the shift was posted. Zero is immediately. Null for none.</summary>
    public int? MinutesAfterPost { get; set; }

    /// <summary>Due once the shift starts within this many minutes. Null for none.</summary>
    public int? MinutesBeforeStart { get; set; }

    /// <summary>Percent for widening the radius, or dollars per hour for an incentive. Zero for the other actions.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal Amount { get; set; }

    // Navigation properties
    public virtual Facility Facility { get; set; }
}
