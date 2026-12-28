using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Rating.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Rating.Utilities;

public static class Extensions
{
    public static RatingModel ToModel(this DbEntity.ShiftRating item) => new()
    {
        RatingId = item.Id,
        BookingId = item.BookingId,
        RatedParty = item.RatedParty,
        Stars = item.Stars,
        Note = item.Note,
    };
}
