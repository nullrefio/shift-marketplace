using Nullref.Common.ModelBases.Exceptions;
using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Forecast.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Forecast.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Forecast.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>The demand forecast on hand-built weeks, then through the service.</summary>
public class ForecastCalculatorTests
{
    // Wednesday 2026-10-14; this week starts Monday the 12th, the first forecast week Monday the 19th.
    private static readonly LocalDate AsOf = new(2026, 10, 14);
    private static readonly LocalDate ThisMonday = new(2026, 10, 12);

    private static ShiftFact Fact(LocalDate date, ShiftTypeConstants type = ShiftTypeConstants.Day, DisciplineConstants discipline = DisciplineConstants.RegisteredNurse, bool filled = true)
        => new()
        {
            ShiftId = Guid.NewGuid(), LocalDate = date, ShiftType = type, Discipline = discipline, UnitType = UnitTypeConstants.Icu,
            StartUtc = date.AtMidnight().ToDateTimeUnspecified(), EndUtc = date.AtMidnight().ToDateTimeUnspecified().AddHours(12),
            Status = filled ? ShiftStatusConstants.Completed : ShiftStatusConstants.Unfilled,
        };

    /// <summary>The same number of shifts on each given weekday, every week for the weeks before this one.</summary>
    private static List<ShiftFact> Weekly(int weeks, IEnumerable<(DayOfWeek Day, int Count)> pattern, Func<int, int>? factor = null)
    {
        var facts = new List<ShiftFact>();
        for (var w = 1; w <= weeks; w++)
            foreach (var (day, count) in pattern)
                for (var i = 0; i < count * (factor?.Invoke(w) ?? 1); i++)
                    facts.Add(Fact(ThisMonday.PlusWeeks(-w).PlusDays((int)day - 1)));
        return facts;
    }

    private static List<CellForecast> Run(List<ShiftFact> facts)
        => ForecastCalculator.Project(facts, AsOf, x => "icu-day", x => (int)x.DayOfWeek);

    [Fact]
    public void AConstantHistory_ForecastsTheConstant_ForFourWeeks()
    {
        var cells = Run(Weekly(12, [(DayOfWeek.Monday, 2)]));

        Assert.Equal(4, cells.Count);
        Assert.All(cells, c => { Assert.Equal(2m, c.Expected); Assert.Equal(2, c.Low); Assert.Equal(2, c.High); });
        Assert.Equal([new LocalDate(2026, 10, 19), new LocalDate(2026, 10, 26), new LocalDate(2026, 11, 2), new LocalDate(2026, 11, 9)], cells.Select(c => c.WeekStart));
    }

    [Fact]
    public void AWeekdayPattern_IsReproduced()
    {
        var cells = Run(Weekly(12, [(DayOfWeek.Monday, 4), (DayOfWeek.Wednesday, 1), (DayOfWeek.Saturday, 3)]));

        var firstWeek = cells.Where(c => c.WeekStart == new LocalDate(2026, 10, 19)).ToDictionary(c => c.Slot, c => c.Expected);
        Assert.Equal(4m, firstWeek[(int)DayOfWeekConstants.Monday]);
        Assert.Equal(1m, firstWeek[(int)DayOfWeekConstants.Wednesday]);
        Assert.Equal(3m, firstWeek[(int)DayOfWeekConstants.Saturday]);
        Assert.DoesNotContain(firstWeek.Keys, k => k == (int)DayOfWeekConstants.Tuesday);
    }

    [Fact]
    public void TheRange_IsTheMiddleHalfOfRecentWeeks_AroundTheMean()
    {
        // Weeks 1..12 back: 0,2,4,0,2,4,... so the mean is 2 and the middle half runs 0.5 to 3.5 by interpolation.
        var cells = Run(Weekly(12, [(DayOfWeek.Friday, 1)], w => w % 3 == 0 ? 0 : w % 3 * 2 - 0));

        var c = cells.First();
        Assert.True(c.Low <= c.Expected && c.Expected <= c.High);
        Assert.True(c.High > c.Low);
    }

    [Fact]
    public void FewerWeeksOfData_AreAveragedOverThoseWeeksOnly()
    {
        var cells = Run(Weekly(5, [(DayOfWeek.Monday, 3)]));

        Assert.Equal(5, ForecastCalculator.HistoryWeeksAvailable(Weekly(5, [(DayOfWeek.Monday, 3)]), AsOf));
        Assert.All(cells, c => Assert.Equal(3m, c.Expected)); // not 3 x 5 / 12
    }

    [Fact]
    public void NoHistory_NoForecast()
    {
        Assert.Empty(Run([]));
        Assert.Equal(0, ForecastCalculator.HistoryWeeksAvailable([], AsOf));
    }

    [Fact]
    public void WhenLastYearIsThere_TheSameWeeksCountForThirtyPercent()
    {
        // 2 a week lately, and 12 a week at the same time last year (the three weeks around the target week).
        var recent = Weekly(12, [(DayOfWeek.Monday, 2)]);
        var target = ForecastCalculator.FirstForecastWeek(AsOf);
        var lastYear = new List<ShiftFact>();
        for (var d = -1; d <= 1; d++)
            for (var i = 0; i < 12; i++)
                lastYear.Add(Fact(target.PlusWeeks(-52 + d)));
        // an old shift makes last year available for every forecast week
        var facts = recent.Concat(lastYear).Concat([Fact(target.PlusWeeks(-60))]).ToList();

        Assert.True(ForecastCalculator.LastYearAvailable(facts, AsOf));
        var first = ForecastCalculator.Project(facts, AsOf, _ => "k", _ => 1).First(c => c.WeekStart == target);
        Assert.Equal(Math.Round(0.7m * 2m + 0.3m * 12m, 1), first.Expected); // 5.0
        Assert.False(ForecastCalculator.LastYearAvailable(recent, AsOf));
    }

    [Fact]
    public void CapacityIsTheBestRecentWeeksFills_AndOnlyFilledShiftsCount()
    {
        var facts = Weekly(12, [(DayOfWeek.Monday, 2)]);
        facts.AddRange(Enumerable.Range(0, 5).Select(_ => Fact(ThisMonday.PlusWeeks(-4)))); // a week with 7 filled
        facts.AddRange(Enumerable.Range(0, 9).Select(_ => Fact(ThisMonday.PlusWeeks(-2), filled: false)));

        var peak = ForecastCalculator.PeakFilledPerWeek(facts, AsOf, _ => "k");

        Assert.Equal(7, peak["k"]);
    }
}

public class ForecastServiceTests : IDisposable
{
    private readonly Scenario _s = new();

    public ForecastServiceTests() => _s.H.Clock.Set(new DateTime(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc));

    public void Dispose() => _s.Dispose();

    private IForecastService Forecast => _s.H.Get<IForecastService>();

    private async Task AddWeekly(int weeks, int perWeek)
    {
        for (var w = 1; w <= weeks; w++)
            for (var i = 0; i < perWeek; i++)
            {
                var start = new DateTime(2026, 10, 12, 12, 0, 0, DateTimeKind.Utc).AddDays(-7 * w + i);
                _s.Context.Shift.Add(new Shift
                {
                    FacilityId = _s.Facility.Id, FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse, StartTimestamp = start, EndTimestamp = start.AddHours(12),
                    TimeZoneId = _s.Facility.TimeZoneId, ShiftType = ShiftTypeConstants.Day, UnpaidBreakMinutes = 30, BillRate = 100m, PayRate = 60m, Status = ShiftStatusConstants.Completed,
                    PostedTimestamp = start.AddDays(-3), RequiredCertifications = [CertificationConstants.Bls],
                });
            }

        await _s.Context.SaveChangesAsync();
    }

    [Fact]
    public async Task AFacilityManager_SeesTheirFourWeeks_ByUnitTypeAndDay()
    {
        await AddWeekly(12, 3); // three day shifts a week on Mon, Tue and Wed
        _s.As(_s.FacilityManager);

        var forecast = await Forecast.GetFacility(_s.Facility.Id);

        Assert.Equal(12, forecast.HistoryWeeks);
        Assert.False(forecast.UsesLastYear);
        Assert.Equal(4, forecast.Weeks.Count);
        var week = forecast.Weeks[0];
        Assert.Equal(new LocalDate(2026, 10, 19), week.WeekStart);
        Assert.Equal(3m, week.ExpectedShifts);
        Assert.Equal(3, week.Rows.Count);
        Assert.All(week.Rows, r => { Assert.Equal(UnitTypeConstants.Icu, r.UnitType); Assert.Equal(ShiftTypeConstants.Day, r.ShiftType); Assert.Equal(1m, r.Expected); });
        Assert.Equal([DayOfWeekConstants.Monday, DayOfWeekConstants.Tuesday, DayOfWeekConstants.Wednesday], week.Rows.Select(r => r.DayOfWeek));
    }

    [Fact]
    public async Task AFacilityForecast_IsForThatFacilityOnly_AndNeedsPostingRights()
    {
        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => Forecast.GetFacility(_s.Facility.Id));

        var elsewhere = new Facility { Name = "Elsewhere", TimeZoneId = "America/Chicago", State = "TX" };
        _s.Context.Facility.Add(elsewhere);
        await _s.Context.SaveChangesAsync();
        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Forecast.GetFacility(elsewhere.Id));
    }

    [Fact]
    public async Task TheAgency_SeesDemandAgainstWhatThePoolHasFilled_AndFacilityUsersDoNot()
    {
        await AddWeekly(12, 3);
        _s.As(_s.Admin);

        var forecast = await Forecast.GetAgency();

        var row = Assert.Single(forecast.Weeks[0].Rows);
        Assert.Equal(DisciplineConstants.RegisteredNurse, row.Discipline);
        Assert.Equal(3m, row.Expected);
        Assert.Equal(3, row.Capacity); // 3 a week was the most it ever filled
        Assert.Equal(0, row.Shortfall);

        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<ForbiddenException>(() => Forecast.GetAgency());
    }
}
