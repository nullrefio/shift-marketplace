namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A late cancel, no-show or late check-in. Append-only: drives the reliability score and is never updated or deleted.
/// </summary>
public class ReliabilityEvent : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Note = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public Guid ClinicianId { get; set; }

    [Indexed]
    public Guid? BookingId { get; set; }

    [Required, EnumConstraint(typeof(ReliabilityEventConstants))]
    public ReliabilityEventConstants Kind { get; set; }

    [Required]
    public DateTime OccurredTimestamp { get; set; }

    [MaxLength(MaxLengthValues.Note)]
    public string? Note { get; set; }

    // Navigation properties
    public virtual Clinician Clinician { get; set; }
    public virtual Booking? Booking { get; set; }
}
