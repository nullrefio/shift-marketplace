using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;

/// <summary>
/// How many clinicians could take a shift. History groups the period's shifts by the eligible count recorded when each was posted and
/// shows the fill rate of each group (thin supply fills less); shifts posted before the count was recorded are left out.
/// </summary>
public static class SupplyDepthCalculator
{
    public const int Threshold = 3;

    private static readonly (string Label, int From, int? To)[] s_buckets =
        [("None", 0, 1), ("1 to 2", 1, 3), ("3 to 5", 3, 6), ("6 to 10", 6, 11), ("More than 10", 11, null)];

    public static List<SupplyDepthBucketModel> History(IReadOnlyCollection<ShiftFact> facts)
    {
        var settled = facts.Where(x => x.EligibleCountAtPost is not null && (x.IsFilled || x.Status == ShiftStatusConstants.Unfilled)).ToList();
        return s_buckets.Select(b =>
        {
            var inBucket = settled.Where(x => x.EligibleCountAtPost >= b.From && (b.To is null || x.EligibleCountAtPost < b.To)).ToList();
            var filled = inBucket.Count(x => x.IsFilled);
            return new SupplyDepthBucketModel { Label = b.Label, Shifts = inBucket.Count, Filled = filled, FillRatePercent = AnalyticsMath.Percent(filled, inBucket.Count) };
        }).ToList();
    }
}
