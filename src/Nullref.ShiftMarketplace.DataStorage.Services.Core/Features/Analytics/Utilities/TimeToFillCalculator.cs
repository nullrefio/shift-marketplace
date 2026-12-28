using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;

/// <summary>
/// Time to fill is the first booking's time minus the posted time (a cancelled booking that is rebooked does not restart it): the median,
/// the 75th and 90th percentile, and a histogram. A shift that was never booked has no time to fill and is not in the distribution.
/// </summary>
public static class TimeToFillCalculator
{
    private static readonly (string Label, decimal From, decimal? To)[] s_buckets =
    [
        ("Under 1 hour", 0m, 1m), ("1 to 4 hours", 1m, 4m), ("4 to 12 hours", 4m, 12m), ("12 to 24 hours", 12m, 24m),
        ("1 to 2 days", 24m, 48m), ("2 to 4 days", 48m, 96m), ("Over 4 days", 96m, null),
    ];

    public static TimeToFillDistributionModel Distribution(string key, string label, IEnumerable<ShiftFact> facts)
    {
        var hours = facts.Select(x => x.HoursToFill).Where(x => x is not null).Select(x => x!.Value).ToList();
        return new TimeToFillDistributionModel
        {
            Key = key,
            Label = label,
            Count = hours.Count,
            MedianHours = AnalyticsMath.Percentile(hours, 0.5),
            P75Hours = AnalyticsMath.Percentile(hours, 0.75),
            P90Hours = AnalyticsMath.Percentile(hours, 0.9),
            Histogram = s_buckets.Select(b => new HistogramBucketModel
            {
                Label = b.Label,
                FromHours = b.From,
                ToHours = b.To,
                Count = hours.Count(h => h >= b.From && (b.To is null || h < b.To)),
            }).ToList(),
        };
    }

    public static TimeToFillReportModel Report(IReadOnlyCollection<ShiftFact> facts)
        => new()
        {
            Overall = Distribution("All", "All shifts", facts),
            ByLeadTime = AnalyticsGrouping.Group(facts, AnalyticsGroupByConstants.LeadTime).Select(g => Distribution(g.Key, g.Label, g.Facts)).ToList(),
            ByShiftType = AnalyticsGrouping.Group(facts, AnalyticsGroupByConstants.ShiftType).Select(g => Distribution(g.Key, g.Label, g.Facts)).ToList(),
        };
}
