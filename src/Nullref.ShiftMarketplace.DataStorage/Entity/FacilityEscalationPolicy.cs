namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// Whether a facility's open shifts climb an escalation plan, and the most an escalation may add as incentive.
/// One row per facility; the steps are <see cref="FacilityEscalationStep"/>. With no row, or with <see cref="IsEnabled"/> false, a new
/// shift is offered to every eligible clinician at once, as before.
/// </summary>
public class FacilityEscalationPolicy : AuditableEntityBase
{
    /// <summary>This entity has no string columns; the struct is here so every entity declares one (standards.md section 3).</summary>
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(isUnique: true)]
    public Guid FacilityId { get; set; }

    [Required]
    public bool IsEnabled { get; set; }

    /// <summary>The most the incentive on one shift may reach through escalation (dollars per hour). A shift's own incentive counts towards it.</summary>
    [Required, Column(TypeName = DatabaseConstantValues.MoneyColumnType)]
    public decimal IncentiveCap { get; set; }

    // Navigation properties
    public virtual Facility Facility { get; set; }
}
