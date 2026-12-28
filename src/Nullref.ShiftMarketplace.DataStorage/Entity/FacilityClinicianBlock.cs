namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A facility's "do not send" list. The reason is visible to agency staff only.
/// </summary>
public class FacilityClinicianBlock : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Reason = 1000;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "FacilityClinicianBlockPair", columnIndex: 0, isUnique: true)]
    public Guid FacilityId { get; set; }

    [Required]
    [Indexed(name: "FacilityClinicianBlockPair", columnIndex: 1, isUnique: true)]
    public Guid ClinicianId { get; set; }

    [MaxLength(MaxLengthValues.Reason)]
    public string? Reason { get; set; }

    // Navigation properties
    public virtual Facility Facility { get; set; }
    public virtual Clinician Clinician { get; set; }
}
