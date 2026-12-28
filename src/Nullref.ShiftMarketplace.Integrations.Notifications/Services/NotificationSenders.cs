using Nullref.ShiftMarketplace.Integrations.Notifications.Templates;

namespace Nullref.ShiftMarketplace.Integrations.Notifications.Services;

/// <summary>Writes the notification to the log. "Sent" on this channel means "logged", and it is always on.</summary>
[ScopedLifetime]
public sealed class LogNotificationSender : INotificationSender
{
    private readonly ILogger _logger;

    public LogNotificationSender(ILoggerFactory loggerFactory)
    {
        _logger = loggerFactory.ThrowIfArgumentNull().CreateLogger<LogNotificationSender>();
    }

    public NotificationChannelConstants Channel => NotificationChannelConstants.Log;

    public Task<SenderResult> Send(NotificationRequest request)
    {
        _logger.LogInformation("Notification {Kind} to {Recipient}: {Subject}", request.Kind, request.ToName, request.Subject);
        return Task.FromResult(SenderResult.Sent());
    }
}

/// <summary>Email: renders the template and hands it to the configured <see cref="IEmailTransport"/>. The message is <c>Queued</c> until the delivery job moves it on.</summary>
[ScopedLifetime]
public sealed class EmailNotificationSender : INotificationSender
{
    private readonly IMessageComposer _composer;
    private readonly IEmailTransport _transport;
    private readonly TransportSettings _transports;

    public EmailNotificationSender(IMessageComposer composer, IEmailTransport transport, TransportSettings transports)
    {
        _composer = composer.ThrowIfArgumentNull();
        _transport = transport.ThrowIfArgumentNull();
        _transports = transports.ThrowIfArgumentNull();
    }

    public NotificationChannelConstants Channel => NotificationChannelConstants.Email;

    public async Task<SenderResult> Send(NotificationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ToEmail))
            return SenderResult.Failed("No email address");
        if (_transports.Email != TransportSettings.Simulated)
            return SenderResult.Failed("No email transport is configured");

        var message = await _composer.Compose(request, Channel);
        var result = await _transport.Send(new OutboundMessage(request, Channel, request.ToEmail, message.Subject, message.Text, message.Html, message.TemplateKey, null));
        return result.Failure is null ? SenderResult.Queued(result.OutboxId!.Value) : SenderResult.Failed(result.Failure);
    }
}

/// <summary>Push, using the <c>DeviceToken</c> pattern: needs an active device token for the recipient's account.</summary>
[ScopedLifetime]
public sealed class PushNotificationSender : INotificationSender
{
    private readonly DataContext _context;
    private readonly IMessageComposer _composer;
    private readonly IPushTransport _transport;
    private readonly TransportSettings _transports;

    public PushNotificationSender(DataContext context, IMessageComposer composer, IPushTransport transport, TransportSettings transports)
    {
        _context = context.ThrowIfArgumentNull();
        _composer = composer.ThrowIfArgumentNull();
        _transport = transport.ThrowIfArgumentNull();
        _transports = transports.ThrowIfArgumentNull();
    }

    public NotificationChannelConstants Channel => NotificationChannelConstants.Push;

    public async Task<SenderResult> Send(NotificationRequest request)
    {
        if (request.RecipientUserId is null)
            return SenderResult.Failed("No recipient account");

        var token = await _context.DeviceToken.AsNoTracking()
            .Where(x => x.AppUserId == request.RecipientUserId && x.IsActive)
            .OrderByDescending(x => x.CreatedTimestamp)
            .Select(x => x.Token)
            .FirstOrDefaultAsync();
        if (token is null)
            return SenderResult.Failed("No device token registered");
        if (_transports.Push != TransportSettings.Simulated)
            return SenderResult.Failed("No push transport is configured");

        var message = await _composer.Compose(request, Channel);
        var result = await _transport.Send(new OutboundMessage(request, Channel, $"device:{token[^Math.Min(8, token.Length)..]}", message.Subject, message.Text, null, message.TemplateKey, null));
        return result.Failure is null ? SenderResult.Queued(result.OutboxId!.Value) : SenderResult.Failed(result.Failure);
    }
}

/// <summary>
/// Text message. Needs a clinician with a phone number who has opted in; held overnight (the recipient's own quiet hours) and sent
/// when the window ends. The text carries a short link to the shift.
/// </summary>
[ScopedLifetime]
public sealed class SmsNotificationSender : INotificationSender
{
    private readonly DataContext _context;
    private readonly IMessageComposer _composer;
    private readonly ISmsTransport _transport;
    private readonly TransportSettings _transports;
    private readonly NotificationSettings _settings;
    private readonly IDateService _dateService;

    public SmsNotificationSender(DataContext context, IMessageComposer composer, ISmsTransport transport, TransportSettings transports, NotificationSettings settings, IDateService dateService)
    {
        _context = context.ThrowIfArgumentNull();
        _composer = composer.ThrowIfArgumentNull();
        _transport = transport.ThrowIfArgumentNull();
        _transports = transports.ThrowIfArgumentNull();
        _settings = settings.ThrowIfArgumentNull();
        _dateService = dateService.ThrowIfArgumentNull();
    }

    /// <summary>How long after the clinician's own text the quiet hours are set aside.</summary>
    public const int ConversationMinutes = 10;

    public NotificationChannelConstants Channel => NotificationChannelConstants.Sms;

    public async Task<SenderResult> Send(NotificationRequest request)
    {
        if (request.ClinicianId is null)
            return SenderResult.Skipped("Texts go to clinicians only");

        var clinician = await _context.Clinician.AsNoTracking()
            .Where(x => x.Id == request.ClinicianId)
            .Select(x => new { x.Phone, x.SmsOptedIn, x.TimeZoneId })
            .FirstOrDefaultAsync();
        if (clinician is null || string.IsNullOrWhiteSpace(clinician.Phone))
            return SenderResult.Skipped("No phone number");
        if (!clinician.SmsOptedIn)
            return SenderResult.Skipped("No text consent");
        if (_transports.Sms != TransportSettings.Simulated)
            return SenderResult.Failed("No text transport is configured");

        var now = _dateService.CurrentDate;
        // A clinician who has just texted us is in a conversation: answer now, whatever the hour (their own message started it).
        var recent = now.AddMinutes(-ConversationMinutes);
        var inConversation = await _context.SmsInbound.AsNoTracking().AnyAsync(x => x.ClinicianId == request.ClinicianId && x.ReceivedTimestamp > recent);
        var release = inConversation ? null : QuietHours.ReleaseAt(now, clinician.TimeZoneId, _settings.QuietHoursStartHour, _settings.QuietHoursEndHour);

        var message = await _composer.Compose(request, Channel);
        var result = await _transport.Send(new OutboundMessage(request, Channel, clinician.Phone, null, message.Text, null, message.TemplateKey, release));
        if (result.Failure is not null)
            return SenderResult.Failed(result.Failure);

        return SenderResult.Queued(result.OutboxId!.Value, release is null ? null : "Held until quiet hours end");
    }
}

/// <summary>
/// The in-app copy: lands in the recipient's own message list at once (no transport). A clinician sees it on their Messages page.
/// </summary>
[ScopedLifetime]
public sealed class InAppNotificationSender : OutboxWriter, INotificationSender
{
    private readonly IMessageComposer _composer;

    public InAppNotificationSender(DataContext context, IDateService dateService, IMessageComposer composer)
        : base(context, dateService, "ia")
    {
        _composer = composer.ThrowIfArgumentNull();
    }

    public NotificationChannelConstants Channel => NotificationChannelConstants.InApp;

    public async Task<SenderResult> Send(NotificationRequest request)
    {
        if (request.RecipientUserId is null && request.ClinicianId is null)
            return SenderResult.Skipped("No account to show it to");

        var message = await _composer.Compose(request, NotificationChannelConstants.Push);
        var written = await Write(new OutboundMessage(request, Channel, request.ToName, request.Subject, message.Text, null, $"{request.Kind}.InApp", null), NotificationStatusConstants.Delivered);
        return SenderResult.Delivered(written.OutboxId!.Value);
    }
}
