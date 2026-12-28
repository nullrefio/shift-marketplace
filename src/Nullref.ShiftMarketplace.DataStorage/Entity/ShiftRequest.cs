namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A clinician asking for a request-mode shift. The facility accepts one and the rest are declined.
/// </summary>
public class ShiftRequest : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Note = 1000;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "ShiftRequestShiftClinician", columnIndex: 0, isUnique: true)]
    public Guid ShiftId { get; set; }

    [Required]
    [Indexed(name: "ShiftRequestShiftClinician", columnIndex: 1, isUnique: true)]
    public Guid ClinicianId { get; set; }

    [Required, EnumConstraint(typeof(ShiftRequestStatusConstants))]
    public ShiftRequestStatusConstants Status { get; set; } = ShiftRequestStatusConstants.Pending;

    [MaxLength(MaxLengthValues.Note)]
    public string? Note { get; set; }

    [Required]
    public DateTime RequestedTimestamp { get; set; }

    public DateTime? DecidedTimestamp { get; set; }

    // Navigation properties
    public virtual Shift Shift { get; set; }
    public virtual Clinician Clinician { get; set; }
}
