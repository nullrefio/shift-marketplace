using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;

/// <summary>Where shifts go unfilled: unit type by day of the week by shift type, with the revenue each cell left on the table (P3).</summary>
public static class UnmetDemandCalculator
{
    public static UnmetDemandReportModel Report(IReadOnlyCollection<ShiftFact> facts)
    {
        var missed = facts.Where(x => x.IsMissed).ToList();
        var cells = missed
            .GroupBy(x => (x.UnitType, x.DayOfWeek, x.ShiftType))
            .Select(g => new UnmetDemandCellModel
            {
                UnitType = g.Key.UnitType,
                DayOfWeek = g.Key.DayOfWeek,
                ShiftType = g.Key.ShiftType,
                Unfilled = g.Count(),
                MissedRevenue = AnalyticsMath.Money(g.Sum(x => x.BillRate * x.GrossHours)),
            })
            .OrderBy(x => x.UnitType).ThenBy(x => x.DayOfWeek).ThenBy(x => x.ShiftType)
            .ToList();
        return new UnmetDemandReportModel
        {
            Cells = cells,
            TotalUnfilled = missed.Count,
            TotalMissedRevenue = AnalyticsMath.Money(missed.Sum(x => x.BillRate * x.GrossHours)),
        };
    }
}
