using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;

/// <summary>A clinician and what they have worked, for the pool numbers.</summary>
public sealed record PoolClinicianFact(Guid ClinicianId, DisciplineConstants Discipline, decimal WeeklyAvailableHours, IReadOnlyList<WorkedShiftFact> Worked);

/// <summary>A worked shift: where, when and for how long.</summary>
public sealed record WorkedShiftFact(Guid FacilityId, DateTime StartUtc, decimal Hours);

/// <summary>
/// Active (worked in the 30 days to <c>asOf</c>), new (their first shift ever fell in those days), lapsed (worked in the 90 days before, not
/// in the 30), utilisation (hours worked over hours available in those 30 days) and repeat rate (worked shifts in the period that went to
/// someone who had already worked at that facility).
/// </summary>
public static class ClinicianPoolCalculator
{
    public const int ActiveDays = 30;
    public const int LapsedDays = 90;
    public const decimal DefaultWeeklyHours = 24m;

    public static ClinicianPoolRowModel Summarise(string key, string label, IReadOnlyCollection<PoolClinicianFact> clinicians, DateTime asOfUtc, DateTime periodStartUtc)
    {
        var activeFrom = asOfUtc.AddDays(-ActiveDays);
        var lapsedFrom = activeFrom.AddDays(-LapsedDays);

        bool WorkedIn(PoolClinicianFact c, DateTime from, DateTime to) => c.Worked.Any(w => w.StartUtc >= from && w.StartUtc < to);
        var active = clinicians.Where(c => WorkedIn(c, activeFrom, asOfUtc)).ToList();
        var isNew = active.Count(c => c.Worked.Min(w => w.StartUtc) >= activeFrom);
        var lapsed = clinicians.Count(c => !WorkedIn(c, activeFrom, asOfUtc) && WorkedIn(c, lapsedFrom, activeFrom));

        var workedHours = clinicians.Sum(c => c.Worked.Where(w => w.StartUtc >= activeFrom && w.StartUtc < asOfUtc).Sum(w => w.Hours));
        var availableHours = clinicians.Sum(c => c.WeeklyAvailableHours) * ActiveDays / 7m;

        // Repeat: of the shifts worked in the period, how many went to a clinician with an earlier shift at the same facility.
        var inPeriod = 0;
        var repeat = 0;
        foreach (var clinician in clinicians)
            foreach (var shift in clinician.Worked.Where(w => w.StartUtc >= periodStartUtc && w.StartUtc < asOfUtc))
            {
                inPeriod++;
                if (clinician.Worked.Any(w => w.FacilityId == shift.FacilityId && w.StartUtc < shift.StartUtc))
                    repeat++;
            }

        return new ClinicianPoolRowModel
        {
            Key = key,
            Label = label,
            Clinicians = clinicians.Count,
            Active = active.Count,
            New = isNew,
            Lapsed = lapsed,
            UtilisationPercent = AnalyticsMath.Percent(workedHours, availableHours),
            RepeatPercent = AnalyticsMath.Percent(repeat, inPeriod),
        };
    }

    public static ClinicianPoolReportModel Report(IReadOnlyCollection<PoolClinicianFact> clinicians, DateTime asOfUtc, DateTime periodStartUtc)
        => new()
        {
            Totals = Summarise("All", "All", clinicians, asOfUtc, periodStartUtc),
            Rows = clinicians.GroupBy(x => x.Discipline).OrderBy(g => g.Key)
                .Select(g => Summarise(g.Key.ToString(), AnalyticsMath.Label(g.Key), g.ToList(), asOfUtc, periodStartUtc)).ToList(),
        };
}
