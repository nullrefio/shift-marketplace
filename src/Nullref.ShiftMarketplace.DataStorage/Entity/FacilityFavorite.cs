namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A clinician a facility wants to see first. Favourites are notified first and ranked first among requests.
/// </summary>
public class FacilityFavorite : AuditableEntityBase
{
    /// <summary>This entity has no string columns; the struct is here so every entity declares one (standards.md section 3).</summary>
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "FacilityFavoritePair", columnIndex: 0, isUnique: true)]
    public Guid FacilityId { get; set; }

    [Required]
    [Indexed(name: "FacilityFavoritePair", columnIndex: 1, isUnique: true)]
    public Guid ClinicianId { get; set; }

    // Navigation properties
    public virtual Facility Facility { get; set; }
    public virtual Clinician Clinician { get; set; }
}
