using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Utilities;

public static class Extensions
{
    public static BaselineModel ToModel(this DbEntity.FacilityCostBaseline x) => new()
    {
        BaselineId = x.Id,
        FacilityId = x.FacilityId,
        Discipline = x.Discipline,
        EffectiveFrom = LocalDate.FromDateOnly(x.EffectiveFrom),
        HourlyCost = x.HourlyCost,
        Label = x.Label,
    };

    public static BudgetModel ToModel(this DbEntity.FacilityBudget x) => new()
    {
        BudgetId = x.Id,
        FacilityId = x.FacilityId,
        FacilityUnitId = x.FacilityUnitId,
        UnitName = x.FacilityUnit?.Name,
        Month = LocalDate.FromDateOnly(x.Month),
        Amount = x.Amount,
    };
}
