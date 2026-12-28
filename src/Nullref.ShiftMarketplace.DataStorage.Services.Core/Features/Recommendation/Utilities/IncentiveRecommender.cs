using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Recommendation.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Recommendation.Utilities;

/// <summary>
/// Which incentive to put on a shift about to be posted: the lowest one that gave similar shifts (same discipline, same
/// type of shift, same lead-time bucket) a fill rate of at least 85%, taken from the facility's own shifts and, when it has too few, from every
/// facility's. When none reached 85% it names the best that history shows, and says so. Pure: it reads a list of shift facts and nothing else.
/// </summary>
public static class IncentiveRecommender
{
    public const decimal TargetFillPercent = 85m;

    /// <summary>Settled similar shifts needed before a set of history is used at all.</summary>
    public const int MinimumShifts = 10;

    /// <summary>Shifts needed in one incentive band (or without an incentive) to quote its fill rate.</summary>
    public const int MinimumPerBand = 3;

    /// <summary>Incentives are grouped to the nearest five dollars so $24 and $25 count together.</summary>
    public const decimal BandSize = 5m;

    private sealed record Choice(decimal Amount, decimal? FillWith, int WithCount, bool MeetsTarget);

    public static RecommendationModel Recommend(IReadOnlyCollection<ShiftFact> history, Guid facilityId, string facilityName, DisciplineConstants discipline, ShiftTypeConstants shiftType, LeadTimeBucketConstants lead)
    {
        // Settled shifts only: still-open and cancelled ones have no outcome. A float pool shift is the facility's own staff, so it says nothing about the agency.
        var similar = history.Where(x => !x.IsFloatPool && x.Discipline == discipline && x.ShiftType == shiftType && x.LeadTime == lead
            && (x.IsFilled || x.Status == ShiftStatusConstants.Unfilled)).ToList();
        var own = similar.Where(x => x.FacilityId == facilityId).ToList();

        foreach (var (scope, basis, who) in new[]
        {
            (own, RecommendationBasisConstants.Facility, $"at {facilityName}"),
            (similar, RecommendationBasisConstants.Agency, "across all facilities"),
        })
        {
            if (scope.Count < MinimumShifts)
                continue;
            var result = Evaluate(scope, basis, who);
            if (result is not null)
                return result;
        }

        return new RecommendationModel
        {
            IncentiveAmount = 0m,
            Basis = RecommendationBasisConstants.RateCard,
            SampleSize = similar.Count,
            Summary = $"Not enough similar shifts yet to suggest an incentive ({similar.Count} found). The rate card applies.",
        };
    }

    private static RecommendationModel? Evaluate(List<ShiftFact> scope, RecommendationBasisConstants basis, string who)
    {
        var without = scope.Where(x => x.IncentiveAmount <= 0).ToList();
        var withoutFill = without.Count >= MinimumPerBand ? FillRate(without) : null;
        var basisText = $"Based on {scope.Count} similar shifts {who}.";

        if (withoutFill >= TargetFillPercent)
            return Build(0m, basis, scope.Count, null, 0, withoutFill, without.Count, true,
                $"No incentive needed: {Whole(withoutFill)}% of {without.Count} similar shifts filled without one. {basisText}");

        var bands = scope.Where(x => x.IncentiveAmount > 0)
            .GroupBy(x => Math.Max(BandSize, Math.Round(x.IncentiveAmount / BandSize, MidpointRounding.AwayFromZero) * BandSize))
            .Where(g => g.Count() >= MinimumPerBand)
            .Select(g => new Choice(g.Key, FillRate(g.ToList()), g.Count(), (FillRate(g.ToList()) ?? 0m) >= TargetFillPercent))
            .ToList();
        if (bands.Count == 0)
            return null;

        var pick = bands.Where(x => x.MeetsTarget).OrderBy(x => x.Amount).FirstOrDefault()
            ?? bands.OrderByDescending(x => x.FillWith).ThenBy(x => x.Amount).First();
        // An incentive that did no better than none is not worth suggesting, even if nothing reached the target.
        if (!pick.MeetsTarget && withoutFill is not null && (pick.FillWith ?? 0m) <= withoutFill)
            return Build(0m, basis, scope.Count, null, 0, withoutFill, without.Count, false,
                $"No incentive has helped similar shifts: {Whole(withoutFill)}% of {without.Count} filled without one, and the best with one was {Whole(pick.FillWith)}%. {basisText}");

        var against = withoutFill is null ? string.Empty : $", against {Whole(withoutFill)}% of {without.Count} without";
        var lead = pick.MeetsTarget
            ? $"Add ${pick.Amount:0}: {Whole(pick.FillWith)}% of {pick.WithCount} similar shifts with about that incentive filled{against}."
            : $"Add ${pick.Amount:0}: the best seen is {Whole(pick.FillWith)}% filled across {pick.WithCount} similar shifts{against}, short of the {Whole(TargetFillPercent)}% target.";
        return Build(pick.Amount, basis, scope.Count, pick.FillWith, pick.WithCount, withoutFill, without.Count, pick.MeetsTarget, $"{lead} {basisText}");
    }

    private static RecommendationModel Build(decimal amount, RecommendationBasisConstants basis, int sample, decimal? fillWith, int withCount, decimal? fillWithout, int withoutCount, bool meets, string summary)
        => new()
        {
            IncentiveAmount = amount, Basis = basis, SampleSize = sample, FillRateWithPercent = fillWith, WithSampleSize = withCount,
            FillRateWithoutPercent = fillWithout, WithoutSampleSize = withoutCount, MeetsTarget = meets, Summary = summary,
        };

    private static decimal? FillRate(IReadOnlyCollection<ShiftFact> shifts)
        => AnalyticsMath.Percent(shifts.Count(x => x.IsFilled), shifts.Count);

    private static string Whole(decimal? percent) => Math.Round(percent ?? 0m, MidpointRounding.AwayFromZero).ToString("0");
}
