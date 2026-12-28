namespace Nullref.ShiftMarketplace.Integrations.Notifications;

/// <summary>
/// One thing to tell one person. <see cref="RecipientUserId"/> is the account that gets a push (a clinician's <c>AppUserId</c>).
/// <see cref="Fields"/> are the merge fields for the templates (facility, when, link...); <see cref="Subject"/> and <see cref="Body"/>
/// are always available to a template as <c>{{subject}}</c> and <c>{{body}}</c>.
/// </summary>
public sealed record NotificationRequest(
    NotificationKindConstants Kind,
    Guid? ClinicianId,
    Guid? RecipientUserId,
    Guid? ShiftId,
    string ToName,
    string? ToEmail,
    string Subject,
    string Body,
    IReadOnlyDictionary<string, string>? Fields = null);

/// <summary>
/// The one seam through which the marketplace tells a person something (decision D10). <b>Never throws</b>: a notification that
/// cannot be delivered must not undo the booking it announces. Every send, skipped or failed, is written to
/// <c>notification_log</c> with the reason; every message that goes out is also kept in full in <c>notification_outbox</c>.
/// </summary>
public interface INotificationService
{
    Task Send(NotificationRequest request);
}

/// <summary>What a sender did, in the words of <c>notification_log</c>: its status, a reason when there is one, and the outbox row it wrote.</summary>
public sealed record SenderResult(NotificationStatusConstants Status, string? Reason = null, Guid? OutboxId = null)
{
    public static SenderResult Sent() => new(NotificationStatusConstants.Sent);

    public static SenderResult Queued(Guid outboxId, string? reason = null) => new(NotificationStatusConstants.Queued, reason, outboxId);

    public static SenderResult Delivered(Guid outboxId) => new(NotificationStatusConstants.Delivered, null, outboxId);

    public static SenderResult Skipped(string reason) => new(NotificationStatusConstants.Skipped, reason);

    public static SenderResult Failed(string reason) => new(NotificationStatusConstants.Failed, reason);
}

/// <summary>One delivery channel. The service decides whether a channel may be used (kill switch, throttle); the sender only delivers.</summary>
public interface INotificationSender
{
    NotificationChannelConstants Channel { get; }

    Task<SenderResult> Send(NotificationRequest request);
}

/// <summary>A rendered, addressed message handed to a transport.</summary>
public sealed record OutboundMessage(
    NotificationRequest Request,
    NotificationChannelConstants Channel,
    string To,
    string? Subject,
    string BodyText,
    string? BodyHtml,
    string TemplateKey,
    DateTime? NotBeforeUtc);

/// <summary>What a transport says back: the provider's id for the message, or why it refused.</summary>
public sealed record TransportResult(string? ProviderMessageId, Guid? OutboxId, string? Failure)
{
    public static TransportResult Accepted(string providerMessageId, Guid outboxId) => new(providerMessageId, outboxId, null);
}

/// <summary>Carries an email. // TODO(phase5-stub:EMAIL-TRANSPORT): the live one needs SMTP or SES credentials and a bounce webhook.</summary>
public interface IEmailTransport
{
    Task<TransportResult> Send(OutboundMessage message);
}

/// <summary>Carries a text. // TODO(phase5-stub:SMS-TRANSPORT): the live one needs a provider account, a registered sender number (10DLC) and a delivery-receipt webhook.</summary>
public interface ISmsTransport
{
    Task<TransportResult> Send(OutboundMessage message);
}

/// <summary>Carries a push. // TODO(phase5-stub:PUSH-TRANSPORT): the live one needs FCM and APNs keys.</summary>
public interface IPushTransport
{
    Task<TransportResult> Send(OutboundMessage message);
}
