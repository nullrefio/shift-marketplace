namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// After a completed shift the facility rates the clinician and the clinician rates the facility (1-5, optional note).
/// </summary>
public class ShiftRating : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Note = 1000;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "ShiftRatingBookingTarget", columnIndex: 0, isUnique: true)]
    public Guid BookingId { get; set; }

    /// <summary>Who is being rated.</summary>
    [Required, EnumConstraint(typeof(RatedPartyConstants))]
    [Indexed(name: "ShiftRatingBookingTarget", columnIndex: 1, isUnique: true)]
    public RatedPartyConstants RatedParty { get; set; }

    /// <summary>1 to 5.</summary>
    [Required]
    public int Stars { get; set; }

    [MaxLength(MaxLengthValues.Note)]
    public string? Note { get; set; }

    // Navigation properties
    public virtual Booking Booking { get; set; }
}
