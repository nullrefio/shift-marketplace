using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Services;
using NodaTime;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Who may read and edit the value numbers, savings across a baseline change, and the warning before posting.</summary>
public class ValueServiceTests : IDisposable
{
    private readonly Scenario _s = new();

    public void Dispose() => _s.Dispose();

    private IValueService Value => _s.H.Get<IValueService>();

    private async Task AddShift(ShiftStatusConstants status, DateTime startUtc, FacilityUnit? unit = null, Facility? facility = null)
    {
        facility ??= _s.Facility;
        unit ??= _s.Icu;
        _s.Context.Shift.Add(new Shift
        {
            FacilityId = facility.Id, FacilityUnitId = unit.Id, Discipline = DisciplineConstants.RegisteredNurse, StartTimestamp = startUtc, EndTimestamp = startUtc.AddHours(12),
            TimeZoneId = facility.TimeZoneId, ShiftType = ShiftTypeConstants.Day, UnpaidBreakMinutes = 30, BillRate = 100m, PayRate = 60m, Status = status,
            PostedTimestamp = startUtc.AddDays(-3), RequiredCertifications = [CertificationConstants.Bls],
        });
        await _s.Context.SaveChangesAsync();
    }

    private static SaveBaselineModel Baseline(decimal cost, LocalDate from) => new() { Discipline = DisciplineConstants.RegisteredNurse, EffectiveFrom = from, HourlyCost = cost, Label = "Agency rate" };

    [Fact]
    public async Task Savings_FollowTheBaselineInForceOnEachShiftDate()
    {
        // The clock is 14 October 2026. Two worked shifts: 5 October and 12 October, both 11.5 billed hours at 100.
        await AddShift(ShiftStatusConstants.Completed, new DateTime(2026, 10, 5, 13, 0, 0, DateTimeKind.Utc));
        await AddShift(ShiftStatusConstants.Completed, new DateTime(2026, 10, 12, 13, 0, 0, DateTimeKind.Utc));
        _s.As(_s.Admin);
        await Value.SaveBaseline(_s.Facility.Id, Baseline(120m, new LocalDate(2026, 1, 1)));
        await Value.SaveBaseline(_s.Facility.Id, Baseline(140m, new LocalDate(2026, 10, 10)));

        var value = await Value.GetFacility(_s.Facility.Id);

        var month = value.Savings.Single(x => x.Period == "Month");
        Assert.Equal(690m, month.Savings);
        Assert.Equal(2300m, month.Spend);
        Assert.Equal(690m, value.Savings.Single(x => x.Period == "YearToDate").Savings);
        Assert.Empty(value.DisciplinesWithoutBaseline);
    }

    [Fact]
    public async Task WithoutABaseline_NoSavingsAreShown_AndTheDisciplineIsListed()
    {
        await AddShift(ShiftStatusConstants.Completed, new DateTime(2026, 10, 5, 13, 0, 0, DateTimeKind.Utc));
        _s.As(_s.FacilityManager);

        var value = await Value.GetFacility(_s.Facility.Id);

        Assert.All(value.Savings, x => Assert.Null(x.Savings));
        Assert.Equal([DisciplineConstants.RegisteredNurse], value.DisciplinesWithoutBaseline);
        Assert.Equal(1150m, value.Savings.Single(x => x.Period == "Month").Spend);
    }

    [Fact]
    public async Task SavingTheSameBaselineDateTwice_ReplacesIt()
    {
        _s.As(_s.Admin);
        await Value.SaveBaseline(_s.Facility.Id, Baseline(120m, new LocalDate(2026, 1, 1)));
        await Value.SaveBaseline(_s.Facility.Id, Baseline(125m, new LocalDate(2026, 1, 1)));

        var list = await Value.ListBaselines(_s.Facility.Id);

        Assert.Equal(125m, Assert.Single(list).HourlyCost);
    }

    [Fact]
    public async Task OnlyAgencyAdminsAndAccountManagersSetBaselines_AFacilityManagerDoesNot()
    {
        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<ForbiddenException>(() => Value.SaveBaseline(_s.Facility.Id, Baseline(120m, new LocalDate(2026, 1, 1))));
        _s.As(_s.Scheduler);
        await Assert.ThrowsAsync<ForbiddenException>(() => Value.SaveBaseline(_s.Facility.Id, Baseline(120m, new LocalDate(2026, 1, 1))));
    }

    [Fact]
    public async Task ASchedulerAndAClinician_CannotReadTheValuePage_AndAnotherFacilityIsA404ForAManager()
    {
        var other = new Facility { Name = "Other", TimeZoneId = "America/Denver", State = "CO" };
        _s.Context.Facility.Add(other);
        await _s.Context.SaveChangesAsync();

        _s.As(_s.Scheduler);
        await Assert.ThrowsAsync<ForbiddenException>(() => Value.GetFacility(_s.Facility.Id));
        _s.As(_s.NurseUser);
        await Assert.ThrowsAsync<ForbiddenException>(() => Value.GetFacility(_s.Facility.Id));
        _s.As(_s.FacilityManager);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Value.GetFacility(other.Id));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Value.SaveBudget(other.Id, new SaveBudgetModel { Month = new LocalDate(2026, 10, 1), Amount = 100m }));
    }

    [Fact]
    public async Task ABudgetCanBeSetForAUnitAndForTheWholeFacility_AndSavingAMonthTwiceReplacesIt()
    {
        _s.As(_s.FacilityManager);
        await Value.SaveBudget(_s.Facility.Id, new SaveBudgetModel { FacilityUnitId = _s.Icu.Id, Month = new LocalDate(2026, 10, 17), Amount = 5000m });
        await Value.SaveBudget(_s.Facility.Id, new SaveBudgetModel { FacilityUnitId = _s.Icu.Id, Month = new LocalDate(2026, 10, 1), Amount = 6000m });
        await Value.SaveBudget(_s.Facility.Id, new SaveBudgetModel { Month = new LocalDate(2026, 10, 1), Amount = 20000m });
        await Value.SaveBudget(_s.Facility.Id, new SaveBudgetModel { Month = new LocalDate(2026, 10, 9), Amount = 21000m });

        var budgets = await Value.ListBudgets(_s.Facility.Id, 2026);

        Assert.Equal(2, budgets.Count);
        Assert.Equal(21000m, budgets.Single(x => x.FacilityUnitId is null).Amount);
        Assert.Equal(6000m, budgets.Single(x => x.FacilityUnitId == _s.Icu.Id).Amount);
        Assert.All(budgets, x => Assert.Equal(new LocalDate(2026, 10, 1), x.Month));
    }

    [Fact]
    public async Task TheBudgetPage_ShowsWorkedBookedAndOpenWithAProjection()
    {
        await AddShift(ShiftStatusConstants.Completed, new DateTime(2026, 10, 5, 13, 0, 0, DateTimeKind.Utc));
        await AddShift(ShiftStatusConstants.Filled, new DateTime(2026, 10, 20, 13, 0, 0, DateTimeKind.Utc));
        await AddShift(ShiftStatusConstants.Open, new DateTime(2026, 10, 25, 13, 0, 0, DateTimeKind.Utc));
        _s.As(_s.FacilityManager);
        await Value.SaveBudget(_s.Facility.Id, new SaveBudgetModel { FacilityUnitId = _s.Icu.Id, Month = new LocalDate(2026, 10, 1), Amount = 3000m });

        var value = await Value.GetFacility(_s.Facility.Id);

        var icu = value.Budget.Single(x => x.FacilityUnitId == _s.Icu.Id);
        Assert.Equal(1150m, icu.Worked);
        Assert.Equal(1150m, icu.Booked);
        Assert.Equal(1150m, icu.Open);
        Assert.Equal(3450m, icu.Projected);
        Assert.True(icu.OverBudget);
        Assert.Equal("Whole facility", value.Budget[0].Name);
        Assert.Null(value.Budget[0].Budget);
    }

    [Fact]
    public async Task PostingThatWouldPushAUnitOverBudget_WarnsWithTheNumbers_AndOtherwiseDoesNot()
    {
        await AddShift(ShiftStatusConstants.Filled, new DateTime(2026, 10, 20, 13, 0, 0, DateTimeKind.Utc));
        _s.As(_s.FacilityManager);
        var check = new BudgetCheckFilterModel { FacilityUnitId = _s.Icu.Id, Discipline = DisciplineConstants.RegisteredNurse, Start = Scenario.DayShiftStart, End = Scenario.DayShiftEnd, UnpaidBreakMinutes = 30, Shifts = 2 };

        var none = await Value.GetBudgetCheck(_s.Facility.Id, check);
        Assert.False(none.HasBudget);
        Assert.False(none.WouldExceed);

        await Value.SaveBudget(_s.Facility.Id, new SaveBudgetModel { FacilityUnitId = _s.Icu.Id, Month = new LocalDate(2026, 10, 1), Amount = 3000m });
        var warning = await Value.GetBudgetCheck(_s.Facility.Id, check);
        Assert.True(warning.WouldExceed);
        Assert.Equal(3000m, warning.Budget);
        Assert.Equal(1150m, warning.Projected);         // the booked shift already there: 100 x 11.5
        Assert.Equal(2185m, warning.ThisPost);          // two more at 95 x 11.5
        Assert.Equal(3335m, warning.After);

        check.Shifts = 1;
        Assert.False((await Value.GetBudgetCheck(_s.Facility.Id, check)).WouldExceed);     // 2185 is under 3000
    }

    [Fact]
    public async Task TheBudgetWarning_NeverBlocksPosting()
    {
        _s.As(_s.FacilityManager);
        await Value.SaveBudget(_s.Facility.Id, new SaveBudgetModel { FacilityUnitId = _s.Icu.Id, Month = new LocalDate(2026, 10, 1), Amount = 1m });

        var id = await _s.PostShift();

        Assert.NotEqual(Guid.Empty, id);
    }
}
