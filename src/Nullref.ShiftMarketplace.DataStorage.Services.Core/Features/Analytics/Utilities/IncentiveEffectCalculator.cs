using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;

/// <summary>
/// Fill rate and median time to fill with and without an incentive, compared inside the same lead-time bucket so a rush shift is not
/// compared with one posted two weeks out. Shifts that have not settled (open) and cancelled ones are left out of the fill rate.
/// </summary>
public static class IncentiveEffectCalculator
{
    public static IncentiveArmModel Arm(IReadOnlyCollection<ShiftFact> facts)
    {
        var filled = facts.Count(x => x.IsFilled);
        var unfilled = facts.Count(x => x.Status == ShiftStatusConstants.Unfilled);
        var hours = facts.Select(x => x.HoursToFill).Where(x => x is not null).Select(x => x!.Value).ToList();
        return new IncentiveArmModel
        {
            Shifts = filled + unfilled,
            Filled = filled,
            FillRatePercent = AnalyticsMath.Percent(filled, filled + unfilled),
            MedianHoursToFill = AnalyticsMath.Percentile(hours, 0.5),
        };
    }

    private static IEnumerable<IncentiveEffectRowModel> ByLeadTime(string key, string label, IReadOnlyCollection<ShiftFact> facts)
        => facts.Where(x => x.LeadTime is not null)
            .GroupBy(x => x.LeadTime!.Value)
            .OrderBy(g => g.Key)
            .Select(g => new IncentiveEffectRowModel
            {
                Key = key,
                Label = label,
                LeadTime = g.Key,
                WithIncentive = Arm(g.Where(x => x.IncentiveAmount > 0).ToList()),
                WithoutIncentive = Arm(g.Where(x => x.IncentiveAmount <= 0).ToList()),
            });

    public static IncentiveEffectReportModel Report(IReadOnlyCollection<ShiftFact> facts, AnalyticsGroupByConstants? by)
    {
        var cut = by == AnalyticsGroupByConstants.ShiftType ? AnalyticsGroupByConstants.ShiftType : AnalyticsGroupByConstants.Discipline;
        return new IncentiveEffectReportModel
        {
            Overall = ByLeadTime("All", "All shifts", facts).ToList(),
            Rows = AnalyticsGrouping.Group(facts, cut).SelectMany(g => ByLeadTime(g.Key, g.Label, g.Facts)).ToList(),
        };
    }
}
