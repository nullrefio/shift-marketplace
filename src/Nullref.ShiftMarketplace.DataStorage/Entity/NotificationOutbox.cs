namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// One rendered message, addressed and kept in full: what an email, text message or push carries, and where it is in its life
/// (<c>Queued → Sent → Delivered</c>). The transport writes it; a live transport would also send it. The screens read this table,
/// so what a person sees is what the recipient got (decision S2).
/// </summary>
public class NotificationOutbox : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int ToAddress = 254;
        public const int Subject = 300;
        public const int BodyText = 4000;
        public const int BodyHtml = 20000;
        public const int TemplateKey = 100;
        public const int ProviderMessageId = 100;
        public const int FailureReason = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Indexed(name: "NotificationOutboxClinicianQueued", columnIndex: 0)]
    public Guid? ClinicianId { get; set; }

    /// <summary>A bare id (no FK): the staff or facility account the message is for.</summary>
    [Indexed]
    public Guid? RecipientUserId { get; set; }

    [Indexed]
    public Guid? ShiftId { get; set; }

    [Required, EnumConstraint(typeof(NotificationKindConstants))]
    public NotificationKindConstants Kind { get; set; }

    [Required, EnumConstraint(typeof(NotificationChannelConstants))]
    public NotificationChannelConstants Channel { get; set; }

    /// <summary>The email address, phone number or device the message went to.</summary>
    [Required, MaxLength(MaxLengthValues.ToAddress)]
    public string ToAddress { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.Subject)]
    public string? Subject { get; set; }

    [Required, MaxLength(MaxLengthValues.BodyText)]
    public string BodyText { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.BodyHtml)]
    public string? BodyHtml { get; set; }

    /// <summary>Which template produced it: <c>ShiftOffered.Email</c>, and <c>.Custom</c> when an admin's override was used.</summary>
    [Required, MaxLength(MaxLengthValues.TemplateKey)]
    public string TemplateKey { get; set; } = string.Empty;

    [Required, EnumConstraint(typeof(NotificationStatusConstants))]
    [Indexed(name: "NotificationOutboxStatusNotBefore", columnIndex: 0)]
    public NotificationStatusConstants Status { get; set; }

    [MaxLength(MaxLengthValues.ProviderMessageId)]
    public string? ProviderMessageId { get; set; }

    [Required]
    [Indexed(name: "NotificationOutboxClinicianQueued", columnIndex: 1)]
    public DateTime QueuedTimestamp { get; set; }

    /// <summary>Not before this time (a text held to the end of quiet hours). Null means as soon as the next delivery run.</summary>
    [Indexed(name: "NotificationOutboxStatusNotBefore", columnIndex: 1)]
    public DateTime? NotBeforeTimestamp { get; set; }

    public DateTime? SentTimestamp { get; set; }

    public DateTime? DeliveredTimestamp { get; set; }

    [MaxLength(MaxLengthValues.FailureReason)]
    public string? FailureReason { get; set; }
}
