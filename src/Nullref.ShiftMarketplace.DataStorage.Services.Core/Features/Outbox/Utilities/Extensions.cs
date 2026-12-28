using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Outbox.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Outbox.Utilities;

public static class Extensions
{
    public static OutboxSummaryModel ToListModel(this DbEntity.NotificationOutbox x) => new()
    {
        OutboxMessageId = x.Id,
        Kind = x.Kind,
        Channel = x.Channel,
        Status = x.Status,
        Subject = x.Subject,
        Preview = x.BodyText.Length > 200 ? x.BodyText.Substring(0, 200) : x.BodyText,
        ShiftId = x.ShiftId,
        QueuedUtc = Utc(x.QueuedTimestamp),
    };

    public static OutboxMessageModel ToModel(this DbEntity.NotificationOutbox x) => new()
    {
        OutboxMessageId = x.Id,
        ClinicianId = x.ClinicianId,
        ShiftId = x.ShiftId,
        Kind = x.Kind,
        Channel = x.Channel,
        Status = x.Status,
        ToAddress = x.ToAddress,
        Subject = x.Subject,
        BodyText = x.BodyText,
        BodyHtml = x.BodyHtml,
        ProviderMessageId = x.ProviderMessageId,
        QueuedUtc = Utc(x.QueuedTimestamp),
        SentUtc = x.SentTimestamp is { } s ? Utc(s) : null,
        DeliveredUtc = x.DeliveredTimestamp is { } d ? Utc(d) : null,
        NotBeforeUtc = x.NotBeforeTimestamp is { } n ? Utc(n) : null,
    };

    private static LocalDateTime Utc(DateTime value) => LocalDateTime.FromDateTime(DateTime.SpecifyKind(value, DateTimeKind.Unspecified));
}
