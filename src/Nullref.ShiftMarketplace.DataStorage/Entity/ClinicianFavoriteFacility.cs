namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>A facility a clinician likes working at. Its shifts rank higher in "shifts for me" and are offered to the clinician sooner. One row per pair.</summary>
public class ClinicianFavoriteFacility : AuditableEntityBase
{
    /// <summary>This entity has no string columns; the struct is here so every entity declares one (standards.md section 3).</summary>
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "ClinicianFavoriteFacilityPair", columnIndex: 0, isUnique: true)]
    public Guid ClinicianId { get; set; }

    [Required]
    [Indexed(name: "ClinicianFavoriteFacilityPair", columnIndex: 1, isUnique: true)]
    public Guid FacilityId { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
    public virtual Facility Facility { get; set; }
}
