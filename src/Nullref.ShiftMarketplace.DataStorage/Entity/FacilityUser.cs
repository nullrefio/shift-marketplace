namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// Ties a facility-role sign-in account to the one facility it works for, so the service can scope every query to it.
/// </summary>
public class FacilityUser : AuditableEntityBase
{
    /// <summary>This entity has no string columns; the struct is here so every entity declares one (standards.md section 3).</summary>
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "FacilityUserAppUserId", columnIndex: 0, isUnique: true)]
    public Guid AppUserId { get; set; }

    [Required]
    [Indexed]
    public Guid FacilityId { get; set; }

    // Navigation properties
    public virtual AppUser AppUser { get; set; }
    public virtual Facility Facility { get; set; }
}
