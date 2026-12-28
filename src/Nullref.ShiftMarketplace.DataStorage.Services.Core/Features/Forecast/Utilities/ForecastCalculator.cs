using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Forecast.Utilities;

/// <summary>One cell's forecast for one future week.</summary>
public sealed record CellForecast(string Key, int Slot, LocalDate WeekStart, decimal Expected, int Low, int High);

/// <summary>
/// Expected shift demand for the next four weeks. Each cell (a key such as unit type and shift type, plus a slot such as the
/// weekday) is the mean of its last 12 whole weeks' shift counts (fewer if the data starts later), so a weekday pattern is reproduced. When the data reaches back a year, the same week
/// last year (with the weeks either side of it) counts for 30%. The range is the middle half of those 12 weeks. Pure: facts in, cells out.
/// </summary>
public static class ForecastCalculator
{
    public const int HistoryWeeks = 12;
    public const int ForecastWeeks = 4;
    public const decimal LastYearWeight = 0.3m;

    public static LocalDate MondayOf(LocalDate date) => date.PlusDays(-((int)date.DayOfWeek - 1));

    /// <summary>The Monday of the first forecast week: the one after the week <paramref name="asOf"/> is in.</summary>
    public static LocalDate FirstForecastWeek(LocalDate asOf) => MondayOf(asOf).PlusWeeks(1);

    /// <summary>Whole weeks of history before the current week (at most 12) that the facts cover.</summary>
    public static int HistoryWeeksAvailable(IReadOnlyCollection<ShiftFact> facts, LocalDate asOf)
    {
        if (facts.Count == 0)
            return 0;
        var first = MondayOf(facts.Min(x => x.LocalDate));
        var weeks = Period.Between(first, MondayOf(asOf), PeriodUnits.Days).Days / 7;
        return Math.Clamp(weeks, 0, HistoryWeeks);
    }

    public static bool LastYearAvailable(IReadOnlyCollection<ShiftFact> facts, LocalDate asOf)
        => facts.Count > 0 && facts.Min(x => x.LocalDate) <= FirstForecastWeek(asOf).PlusWeeks(-52 - 1);

    /// <summary>Weekly counts per (key, slot) over the history, keyed by the week's Monday.</summary>
    public static Dictionary<(string Key, int Slot), Dictionary<LocalDate, int>> Weekly(IEnumerable<ShiftFact> facts, Func<ShiftFact, string> key, Func<ShiftFact, int> slot)
        => facts.GroupBy(x => (Key: key(x), Slot: slot(x)))
            .ToDictionary(g => g.Key, g => g.GroupBy(x => MondayOf(x.LocalDate)).ToDictionary(w => w.Key, w => w.Count()));

    public static List<CellForecast> Project(IReadOnlyCollection<ShiftFact> facts, LocalDate asOf, Func<ShiftFact, string> key, Func<ShiftFact, int> slot)
    {
        var thisWeek = MondayOf(asOf);
        // Only the weeks the data covers: a facility with five weeks of history is averaged over five, not twelve with seven empty.
        var covered = HistoryWeeksAvailable(facts, asOf);
        if (covered == 0)
            return [];
        var recentWeeks = Enumerable.Range(1, covered).Select(i => thisWeek.PlusWeeks(-i)).ToList();
        var lastYear = LastYearAvailable(facts, asOf);
        var cells = new List<CellForecast>();

        foreach (var ((cellKey, cellSlot), counts) in Weekly(facts, key, slot))
        {
            var recent = recentWeeks.Select(w => counts.GetValueOrDefault(w)).ToList();
            var mean = recent.Average(x => (decimal)x);
            var sorted = recent.Order().Select(x => (decimal)x).ToList();
            var low = (int)AnalyticsMath.Percentile(sorted, 0.25)!.Value;
            var high = (int)Math.Ceiling(AnalyticsMath.Percentile(sorted, 0.75)!.Value);

            for (var i = 1; i <= ForecastWeeks; i++)
            {
                var week = FirstForecastWeek(asOf).PlusWeeks(i - 1);
                var expected = mean;
                if (lastYear)
                {
                    var year = Enumerable.Range(-1, 3).Select(d => counts.GetValueOrDefault(week.PlusWeeks(-52 + d))).Average(x => (decimal)x);
                    expected = (1 - LastYearWeight) * mean + LastYearWeight * year;
                }

                expected = Math.Round(expected, 1);
                cells.Add(new CellForecast(cellKey, cellSlot, week, expected, Math.Min(low, (int)Math.Floor(expected)), Math.Max(high, (int)Math.Ceiling(expected))));
            }
        }

        return cells;
    }

    /// <summary>The most a (key) was filled in any single recent week, for capacity.</summary>
    public static Dictionary<string, int> PeakFilledPerWeek(IReadOnlyCollection<ShiftFact> facts, LocalDate asOf, Func<ShiftFact, string> key)
    {
        var thisWeek = MondayOf(asOf);
        var earliest = thisWeek.PlusWeeks(-HistoryWeeks);
        return facts.Where(x => x.IsFilled && x.LocalDate >= earliest && x.LocalDate < thisWeek)
            .GroupBy(x => (Key: key(x), Week: MondayOf(x.LocalDate)))
            .GroupBy(g => g.Key.Key)
            .ToDictionary(g => g.Key, g => g.Max(w => w.Count()));
    }
}
