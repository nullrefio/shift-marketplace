using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftMessage.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftMessage.Utilities;

public static class Extensions
{
    public static ShiftMessageModel ToModel(this DbEntity.ShiftMessage m, DbEntity.AppUser caller) => new()
    {
        MessageId = m.Id, BookingId = m.BookingId, SenderName = m.SenderName, SenderRole = m.SenderRole, IsMine = m.SenderUserId == caller.Id, Body = m.Body,
        SentUtc = DateTime.SpecifyKind(m.SentTimestamp, DateTimeKind.Utc),
    };
}
