namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// One message in the thread about a booking, between the booked clinician, the facility's users and agency staff.
/// The thread belongs to the booking, so a clinician swapped out of a shift is no longer in it.
/// </summary>
public class ShiftMessage : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int SenderName = 100;
        public const int Body = 1000;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed(name: "ShiftMessageBookingSent", columnIndex: 0)]
    public Guid BookingId { get; set; }

    /// <summary>The facility the shift is at, so a facility user's access is one comparison.</summary>
    [Required]
    public Guid FacilityId { get; set; }

    [Required]
    public Guid SenderUserId { get; set; }

    [Required, EnumConstraint(typeof(UserRoleConstants))]
    public UserRoleConstants SenderRole { get; set; }

    [Required, MaxLength(MaxLengthValues.SenderName)]
    public string SenderName { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.Body)]
    public string Body { get; set; } = string.Empty;

    [Required]
    [Indexed(name: "ShiftMessageBookingSent", columnIndex: 1)]
    public DateTime SentTimestamp { get; set; }

    // Navigation properties
    public virtual Booking Booking { get; set; }
}
