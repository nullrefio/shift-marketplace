using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Utilities;

public static class Extensions
{
    public static PayAdvanceModel ToModel(this DbEntity.PayAdvance x) => new()
    {
        PayAdvanceId = x.Id,
        Amount = x.Amount,
        Fee = x.Fee,
        NetAmount = x.Amount - x.Fee,
        Status = x.Status,
        RequestedUtc = DateTime.SpecifyKind(x.RequestedTimestamp, DateTimeKind.Utc),
        PaidUtc = x.PaidTimestamp is null ? null : DateTime.SpecifyKind(x.PaidTimestamp.Value, DateTimeKind.Utc),
        Destination = x.DestinationLabel,
        Shifts = x.BookingList.Count,
    };
}
