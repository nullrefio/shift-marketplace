using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Report.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Report.Utilities;

public static class Extensions
{
    public static NotificationLogModel ToModel(this DbEntity.NotificationLog x) => new()
    {
        NotificationLogId = x.Id,
        ClinicianId = x.ClinicianId,
        ShiftId = x.ShiftId,
        OutboxMessageId = x.OutboxMessageId,
        Kind = x.Kind,
        Channel = x.Channel,
        Status = x.Status,
        Reason = x.Reason,
        SentUtc = LocalDateTime.FromDateTime(DateTime.SpecifyKind(x.SentTimestamp, DateTimeKind.Unspecified)),
    };
}
