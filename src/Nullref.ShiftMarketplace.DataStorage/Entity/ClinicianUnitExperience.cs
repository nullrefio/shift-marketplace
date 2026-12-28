namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// Years a clinician has worked in a type of unit. The eligibility engine compares it to a shift's minimum experience.
/// </summary>
public class ClinicianUnitExperience : AuditableEntityBase
{
    /// <summary>This entity has no string columns; the struct is here so every entity declares one (standards.md section 3).</summary>
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "ClinicianUnitExperienceClinicianUnit", columnIndex: 0, isUnique: true)]
    public Guid ClinicianId { get; set; }

    [Required, EnumConstraint(typeof(UnitTypeConstants))]
    [Indexed(name: "ClinicianUnitExperienceClinicianUnit", columnIndex: 1, isUnique: true)]
    public UnitTypeConstants UnitType { get; set; }

    [Required]
    public int Years { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
}
