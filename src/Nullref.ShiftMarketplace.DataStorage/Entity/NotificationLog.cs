namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// What was sent to whom, by which channel, and why. Skipped sends (a kill switch, the daily throttle) are logged too, with the reason.
/// </summary>
public class NotificationLog : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Reason = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Indexed(name: "NotificationLogClinicianSent", columnIndex: 0)]
    public Guid? ClinicianId { get; set; }

    /// <summary>Facility or staff recipient: a bare id with no FK (standards section 3).</summary>
    [Indexed]
    public Guid? RecipientUserId { get; set; }

    [Indexed]
    public Guid? ShiftId { get; set; }

    [Required, EnumConstraint(typeof(NotificationKindConstants))]
    public NotificationKindConstants Kind { get; set; }

    [Required, EnumConstraint(typeof(NotificationChannelConstants))]
    public NotificationChannelConstants Channel { get; set; }

    [Required, EnumConstraint(typeof(NotificationStatusConstants))]
    public NotificationStatusConstants Status { get; set; }

    /// <summary>The rendered message this attempt wrote to <c>notification_outbox</c>, when it got that far. A bare id.</summary>
    public Guid? OutboxMessageId { get; set; }

    /// <summary>Why it was skipped or failed.</summary>
    [MaxLength(MaxLengthValues.Reason)]
    public string? Reason { get; set; }

    [Required]
    [Indexed(name: "NotificationLogClinicianSent", columnIndex: 1)]
    public DateTime SentTimestamp { get; set; }

    // Navigation properties
    public virtual Clinician? Clinician { get; set; }
    public virtual Shift? Shift { get; set; }
}
