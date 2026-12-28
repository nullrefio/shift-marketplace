namespace Nullref.ShiftMarketplace.Integrations.Notifications.Services;

/// <summary>
/// Shared by the simulated transports: writes the full message to <c>notification_outbox</c> as <c>Queued</c> and answers with a
/// generated provider message id, the way a provider's API would. <c>OutboxDeliveryJob</c> then moves it to <c>Sent</c> and
/// <c>Delivered</c> like delivery receipts.
/// </summary>
public abstract class OutboxWriter
{
    private readonly DataContext _context;
    private readonly IDateService _dateService;
    private readonly string _providerPrefix;

    protected OutboxWriter(DataContext context, IDateService dateService, string providerPrefix)
    {
        _context = context.ThrowIfArgumentNull();
        _dateService = dateService.ThrowIfArgumentNull();
        _providerPrefix = providerPrefix;
    }

    protected Task<TransportResult> Write(OutboundMessage message, NotificationStatusConstants status = NotificationStatusConstants.Queued)
    {
        var now = _dateService.CurrentDate;
        var row = new DbEntity.NotificationOutbox
        {
            ClinicianId = message.Request.ClinicianId,
            RecipientUserId = message.Request.RecipientUserId,
            ShiftId = message.Request.ShiftId,
            Kind = message.Request.Kind,
            Channel = message.Channel,
            ToAddress = Truncate(message.To, DbEntity.NotificationOutbox.MaxLengthValues.ToAddress),
            Subject = message.Subject is null ? null : Truncate(message.Subject, DbEntity.NotificationOutbox.MaxLengthValues.Subject),
            BodyText = Truncate(message.BodyText, DbEntity.NotificationOutbox.MaxLengthValues.BodyText),
            BodyHtml = message.BodyHtml is null ? null : Truncate(message.BodyHtml, DbEntity.NotificationOutbox.MaxLengthValues.BodyHtml),
            TemplateKey = Truncate(message.TemplateKey, DbEntity.NotificationOutbox.MaxLengthValues.TemplateKey),
            Status = status,
            ProviderMessageId = $"{_providerPrefix}_{Guid.NewGuid():N}"[..(_providerPrefix.Length + 1 + 20)],
            QueuedTimestamp = now,
            NotBeforeTimestamp = message.NotBeforeUtc,
            SentTimestamp = status is NotificationStatusConstants.Sent or NotificationStatusConstants.Delivered ? now : null,
            DeliveredTimestamp = status == NotificationStatusConstants.Delivered ? now : null,
        };
        // Saved by the caller with the log row, in one round trip: the row's id is made here, so the log can point at it already.
        _context.AddItem(row);
        return Task.FromResult(TransportResult.Accepted(row.ProviderMessageId, row.Id));
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}

/// <summary>// TODO(phase5-stub:EMAIL-TRANSPORT): replace with SMTP or SES (credentials, a verified sending domain, and a bounce and complaint webhook).</summary>
[ScopedLifetime]
public sealed class SimulatedEmailTransport : OutboxWriter, IEmailTransport
{
    public SimulatedEmailTransport(DataContext context, IDateService dateService) : base(context, dateService, "em") { }

    public Task<TransportResult> Send(OutboundMessage message) => Write(message);
}

/// <summary>// TODO(phase5-stub:SMS-TRANSPORT): replace with the SMS provider (account, 10DLC sender registration, delivery-receipt webhook).</summary>
[ScopedLifetime]
public sealed class SimulatedSmsTransport : OutboxWriter, ISmsTransport
{
    public SimulatedSmsTransport(DataContext context, IDateService dateService) : base(context, dateService, "sm") { }

    public Task<TransportResult> Send(OutboundMessage message) => Write(message);
}

/// <summary>// TODO(phase5-stub:PUSH-TRANSPORT): replace with FCM and APNs (project keys, the device-token feedback loop).</summary>
[ScopedLifetime]
public sealed class SimulatedPushTransport : OutboxWriter, IPushTransport
{
    public SimulatedPushTransport(DataContext context, IDateService dateService) : base(context, dateService, "pu") { }

    public Task<TransportResult> Send(OutboundMessage message) => Write(message);
}
