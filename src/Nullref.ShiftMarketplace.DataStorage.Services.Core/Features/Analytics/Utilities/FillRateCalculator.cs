using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;

/// <summary>
/// Fill rate, the existing definition: filled (booked, under way or worked) over filled plus unfilled. Open shifts have not settled and
/// cancelled shifts were withdrawn, so neither is in the rate. Drafts are never in a report.
/// </summary>
public static class FillRateCalculator
{
    public static FillRateRowModel Summarise(string key, string label, IReadOnlyCollection<ShiftFact> facts)
    {
        var filled = facts.Count(x => x.IsFilled);
        var unfilled = facts.Count(x => x.Status == ShiftStatusConstants.Unfilled);
        return new FillRateRowModel
        {
            Key = key,
            Label = label,
            Posted = facts.Count,
            Open = facts.Count(x => x.Status == ShiftStatusConstants.Open),
            Filled = filled,
            Completed = facts.Count(x => x.WasWorked),
            Unfilled = unfilled,
            Cancelled = facts.Count(x => x.Status == ShiftStatusConstants.Cancelled),
            FillRatePercent = AnalyticsMath.Percent(filled, filled + unfilled),
        };
    }

    public static FillRateReportModel Report(IReadOnlyCollection<ShiftFact> facts, AnalyticsGroupByConstants? by)
        => new()
        {
            Totals = Summarise("All", "All", facts),
            Rows = AnalyticsGrouping.Group(facts, by ?? AnalyticsGroupByConstants.Facility).Select(g => Summarise(g.Key, g.Label, g.Facts)).ToList(),
        };
}
