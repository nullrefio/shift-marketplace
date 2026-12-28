using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.RateCard.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.RateCard.Utilities;

public static class Extensions
{
    public static RateCardModel ToModel(this DbEntity.RateCard item, bool seesBill, bool seesPay) => new()
    {
        RateCardId = item.Id,
        FacilityId = item.FacilityId,
        Discipline = item.Discipline,
        ShiftType = item.ShiftType,
        BillRate = seesBill ? item.BillRate : null,
        PayRate = seesPay ? item.PayRate : null,
        EffectiveFrom = LocalDate.FromDateOnly(item.EffectiveFrom),
        EffectiveTo = item.EffectiveTo is null ? null : LocalDate.FromDateOnly(item.EffectiveTo.Value),
    };
}
