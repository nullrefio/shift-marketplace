using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.TimesheetPush.Utilities;

public static class Extensions
{
    public static TimesheetPushModel ToModel(this DbEntity.TimesheetPush x) => new()
    {
        PushId = x.Id,
        BookingId = x.BookingId,
        Status = x.Status,
        CreatedUtc = LocalDateTime.FromDateTime(DateTime.SpecifyKind(x.CreatedTimestamp, DateTimeKind.Unspecified)),
        ExternalId = x.ExternalId,
        AttemptCount = x.AttemptCount,
        LastError = x.LastError,
    };
}
