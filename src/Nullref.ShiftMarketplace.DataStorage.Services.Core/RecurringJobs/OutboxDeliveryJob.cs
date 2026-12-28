namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.RecurringJobs;

/// <summary>
/// Moves the simulated messages along the way a provider's receipts would: <c>Queued → Sent</c> when
/// the message is due (a text held for quiet hours waits for its time), then <c>Sent → Delivered</c> a few seconds later. The matching
/// <c>notification_log</c> rows follow, so the staff log shows <c>Delivered</c>.
/// // TODO(phase5-stub:EMAIL-TRANSPORT, SMS-TRANSPORT, PUSH-TRANSPORT): with live transports, receipts arrive by webhook and this job is not needed.
/// </summary>
public class OutboxDeliveryJob : RecurringJobBase
{
    /// <summary>The most messages one run moves, so a backlog after downtime is worked off over a few runs.</summary>
    internal const int BatchSize = 2000;

    private readonly NotificationSettings _settings;

    public OutboxDeliveryJob(IServiceConfiguration serviceConfiguration, NotificationSettings settings)
        : base(serviceConfiguration)
    {
        _settings = settings.ThrowIfArgumentNull();
    }

    /// <summary>Every minute.</summary>
    public override string CronExpression => "0 * * * * *";

    public override async Task Process()
    {
        await Advance();
        if (_settings.DeliveryLagSeconds > 0)
            await Task.Delay(TimeSpan.FromSeconds(_settings.DeliveryLagSeconds));
        await Advance();
    }

    /// <summary>One pass: sends what is due and delivers what was sent at least the delivery lag ago. Public so a test can drive it.</summary>
    public async Task Advance()
    {
        var now = _dateService.CurrentDate;
        var deliverBefore = now.AddSeconds(-_settings.DeliveryLagSeconds);

        var due = await _context.NotificationOutbox
            .Where(x => (x.Status == NotificationStatusConstants.Queued && (x.NotBeforeTimestamp == null || x.NotBeforeTimestamp <= now))
                || (x.Status == NotificationStatusConstants.Sent && x.SentTimestamp <= deliverBefore))
            .OrderBy(x => x.QueuedTimestamp)
            .Take(BatchSize)
            .ToListAsync();
        if (due.Count == 0) return;

        var ids = due.Select(x => (Guid?)x.Id).ToList();
        var logs = (await _context.NotificationLog.Where(x => ids.Contains(x.OutboxMessageId)).ToListAsync())
            .ToLookup(x => x.OutboxMessageId);

        foreach (var message in due)
        {
            if (message.Status == NotificationStatusConstants.Queued)
            {
                message.Status = NotificationStatusConstants.Sent;
                message.SentTimestamp = now;
            }
            else
            {
                message.Status = NotificationStatusConstants.Delivered;
                message.DeliveredTimestamp = now;
            }

            foreach (var log in logs[message.Id])
            {
                log.Status = message.Status;
                if (message.Status == NotificationStatusConstants.Sent) log.Reason = null;
            }
        }

        await _context.SaveChangesAsync();
    }
}
