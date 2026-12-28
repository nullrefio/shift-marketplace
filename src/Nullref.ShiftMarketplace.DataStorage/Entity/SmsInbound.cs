namespace Nullref.ShiftMarketplace.DataStorage.Entity;

/// <summary>
/// A text a clinician sent us, as the provider posted it, and what we did about it. The provider's message id is unique, so a message the
/// provider posts twice is acted on once.
/// </summary>
public class SmsInbound : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int ProviderMessageId = 100;
        public const int Phone = 40;
        public const int Body = 1600;
        public const int Keyword = 30;
        public const int Outcome = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, MaxLength(MaxLengthValues.ProviderMessageId)]
    [Indexed(isUnique: true)]
    public string ProviderMessageId { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.Phone)]
    public string FromPhone { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.Phone)]
    public string ToPhone { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.Body)]
    public string Body { get; set; } = string.Empty;

    /// <summary>The clinician the number belongs to; null when no clinician has it.</summary>
    [Indexed(name: "SmsInboundClinicianReceived", columnIndex: 0)]
    public Guid? ClinicianId { get; set; }

    /// <summary>The word we read the text as: STOP, START, HELP, YES, NO, or UNKNOWN.</summary>
    [Required, MaxLength(MaxLengthValues.Keyword)]
    public string Keyword { get; set; } = string.Empty;

    /// <summary>What happened, in a sentence: "Booked", "Shift already taken", "Unknown number".</summary>
    [Required, MaxLength(MaxLengthValues.Outcome)]
    public string Outcome { get; set; } = string.Empty;

    /// <summary>The shift a YES was about.</summary>
    public Guid? ShiftId { get; set; }

    /// <summary>The outbox row of the text we sent back, when we sent one.</summary>
    public Guid? ReplyOutboxId { get; set; }

    [Required]
    [Indexed(name: "SmsInboundClinicianReceived", columnIndex: 1)]
    public DateTime ReceivedTimestamp { get; set; }

    // Navigation properties
    public virtual Clinician? Clinician { get; set; }
}
