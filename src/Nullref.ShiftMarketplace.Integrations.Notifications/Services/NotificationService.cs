namespace Nullref.ShiftMarketplace.Integrations.Notifications.Services;

/// <summary>
/// Applies the kill switches and the daily offer throttle, delivers through each channel, and writes one <c>notification_log</c>
/// row per channel considered (decision D10). With both kill switches off, only the log channel is "sent".
/// </summary>
[ScopedLifetime]
public sealed class NotificationService : INotificationService
{
    private readonly DataContext _context;
    private readonly NotificationSettings _settings;
    private readonly IDateService _dateService;
    private readonly IReadOnlyList<INotificationSender> _senders;
    private readonly ILogger _logger;

    public NotificationService(
        DataContext context,
        NotificationSettings settings,
        IDateService dateService,
        IEnumerable<INotificationSender> senders,
        ILoggerFactory loggerFactory)
    {
        _context = context.ThrowIfArgumentNull();
        _settings = settings.ThrowIfArgumentNull();
        _dateService = dateService.ThrowIfArgumentNull();
        // One sender per channel. The assembly scan can register a sender twice (the integration assemblies are both referenced and
        // explicitly included), which would write every notification_log row twice; found by NotificationTests on the first real run.
        _senders = senders.ThrowIfArgumentNull().GroupBy(x => x.Channel).Select(x => x.First()).ToList();
        _logger = loggerFactory.ThrowIfArgumentNull().CreateLogger<NotificationService>();
    }

    public async Task Send(NotificationRequest request)
    {
        try
        {
            var now = _dateService.CurrentDate;

            if (await IsThrottled(request, now))
            {
                _context.AddItem(Row(request, NotificationChannelConstants.Log, NotificationStatusConstants.Skipped, "Daily offer limit reached", now));
                await _context.SaveChangesAsync();
                return;
            }

            foreach (var sender in _senders.OrderBy(x => x.Channel))
            {
                var result = await Deliver(sender, request);
                _context.AddItem(Row(request, sender.Channel, result.Status, result.Reason, now, result.OutboxId));
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Notification {Kind} could not be recorded or sent", request.Kind);
        }
    }

    private async Task<SenderResult> Deliver(INotificationSender sender, NotificationRequest request)
    {
        if (sender.Channel == NotificationChannelConstants.Email && !_settings.EmailEnabled)
            return SenderResult.Skipped("Email kill switch is off");
        if (sender.Channel == NotificationChannelConstants.Push && !_settings.PushEnabled)
            return SenderResult.Skipped("Push kill switch is off");
        if (sender.Channel == NotificationChannelConstants.Sms && !_settings.SmsEnabled)
            return SenderResult.Skipped("Text kill switch is off");

        try
        {
            return await sender.Send(request);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Sender {Channel} failed", sender.Channel);
            // A failed save inside the sender leaves rejected rows in the tracker; drop them so the log row below can be saved.
            foreach (var entry in _context.ChangeTracker.Entries().Where(x => x.State == EntityState.Added && x.Entity is DbEntity.NotificationOutbox).ToList())
                entry.State = EntityState.Detached;
            return SenderResult.Failed("Sender error");
        }
    }

    /// <summary>One clinician is not sent dozens of alerts a day: offers beyond the daily limit are logged as skipped.</summary>
    private async Task<bool> IsThrottled(NotificationRequest request, DateTime now)
    {
        if (request.Kind != NotificationKindConstants.ShiftOffered || request.ClinicianId is null)
            return false;

        var dayStart = now.Date;
        var sentToday = await _context.NotificationLog
            .AsNoTracking()
            .CountAsync(x => x.ClinicianId == request.ClinicianId
                && x.Kind == NotificationKindConstants.ShiftOffered
                && x.Channel == NotificationChannelConstants.Log
                && x.Status == NotificationStatusConstants.Sent
                && x.SentTimestamp >= dayStart);

        return sentToday >= _settings.MaxOffersPerClinicianPerDay;
    }

    private static DbEntity.NotificationLog Row(NotificationRequest request, NotificationChannelConstants channel, NotificationStatusConstants status, string? reason, DateTime now, Guid? outboxId = null) => new()
    {
        ClinicianId = request.ClinicianId,
        RecipientUserId = request.RecipientUserId,
        ShiftId = request.ShiftId,
        Kind = request.Kind,
        Channel = channel,
        Status = status,
        Reason = reason,
        OutboxMessageId = outboxId,
        SentTimestamp = now,
    };
}
