using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests;

/// <summary>Savings against a baseline and the projected month-end, on hand-built shifts.</summary>
public class ValueCalculatorTests
{
    private static ShiftFact Shift(ShiftStatusConstants status, LocalDate date, decimal bill = 100m, decimal incentive = 0m, DisciplineConstants discipline = DisciplineConstants.RegisteredNurse)
    {
        var start = date.AtMidnight().ToDateTimeUnspecified().AddHours(13);
        return new ShiftFact
        {
            ShiftId = Guid.NewGuid(), FacilityId = Guid.NewGuid(), FacilityName = "North", FacilityUnitId = Guid.NewGuid(), UnitName = "ICU", Discipline = discipline,
            LocalDate = date, StartUtc = start, EndUtc = start.AddHours(12), UnpaidBreakMinutes = 30, BillRate = bill, PayRate = 60m, IncentiveAmount = incentive, Status = status,
        };
    }

    [Fact]
    public void Savings_UseTheBaselineThatWasInForceOnTheShiftDate()
    {
        var baselines = new[]
        {
            new BaselineFact(DisciplineConstants.RegisteredNurse, new LocalDate(2026, 1, 1), 120m),
            new BaselineFact(DisciplineConstants.RegisteredNurse, new LocalDate(2026, 10, 10), 140m),
        };
        var shifts = new[]
        {
            Shift(ShiftStatusConstants.Completed, new LocalDate(2026, 10, 5)),    // 11.5 h at 100 against 120: 230
            Shift(ShiftStatusConstants.Completed, new LocalDate(2026, 10, 12)),   // 11.5 h at 100 against 140: 460
        };

        var period = ValueCalculator.Savings("Month", new LocalDate(2026, 10, 1), new LocalDate(2026, 10, 31), shifts, baselines);

        Assert.Equal(690m, period.Savings);
        Assert.Equal(2990m, period.BaselineCost);
        Assert.Equal(2300m, period.Spend);
        Assert.Equal(23m, period.BilledHours);
        Assert.Equal(0, period.ShiftsWithoutBaseline);
    }

    [Fact]
    public void ABaselineThatStartsAfterTheShift_DoesNotApply()
    {
        var baselines = new[] { new BaselineFact(DisciplineConstants.RegisteredNurse, new LocalDate(2026, 10, 10), 140m) };

        var period = ValueCalculator.Savings("Month", new LocalDate(2026, 10, 1), new LocalDate(2026, 10, 31), [Shift(ShiftStatusConstants.Completed, new LocalDate(2026, 10, 5))], baselines);

        Assert.Null(period.Savings);
        Assert.Equal(1, period.ShiftsWithoutBaseline);
    }

    [Fact]
    public void WithNoBaseline_SavingsAreNotGuessed_AndTheDisciplineIsNamed()
    {
        var shifts = new[]
        {
            Shift(ShiftStatusConstants.Completed, new LocalDate(2026, 10, 5)),
            Shift(ShiftStatusConstants.Completed, new LocalDate(2026, 10, 6), discipline: DisciplineConstants.RespiratoryTherapist),
        };
        var baselines = new[] { new BaselineFact(DisciplineConstants.RegisteredNurse, new LocalDate(2026, 1, 1), 120m) };

        var period = ValueCalculator.Savings("Month", new LocalDate(2026, 10, 1), new LocalDate(2026, 10, 31), shifts, baselines);

        Assert.Equal(230m, period.Savings);              // only the nurse shift has a baseline
        Assert.Equal(1, period.ShiftsWithoutBaseline);
        Assert.Equal([DisciplineConstants.RespiratoryTherapist], ValueCalculator.DisciplinesWithoutBaseline(shifts, baselines));
        Assert.Null(ValueCalculator.Savings("Month", new LocalDate(2026, 10, 1), new LocalDate(2026, 10, 31), shifts, []).Savings);
    }

    [Fact]
    public void OnlyWorkedShiftsEarnSavings_AndOnlyShiftsInThePeriodCount()
    {
        var baselines = new[] { new BaselineFact(DisciplineConstants.RegisteredNurse, new LocalDate(2026, 1, 1), 120m) };
        var shifts = new[]
        {
            Shift(ShiftStatusConstants.Completed, new LocalDate(2026, 10, 5)),
            Shift(ShiftStatusConstants.Filled, new LocalDate(2026, 10, 20)),
            Shift(ShiftStatusConstants.Completed, new LocalDate(2026, 9, 30)),
        };

        var period = ValueCalculator.Savings("Month", new LocalDate(2026, 10, 1), new LocalDate(2026, 10, 31), shifts, baselines);

        Assert.Equal(230m, period.Savings);
    }

    [Fact]
    public void TheProjectedMonthEnd_IsWorkedPlusBookedPlusOpen_AndFlagsAnOverspend()
    {
        var shifts = new[]
        {
            Shift(ShiftStatusConstants.Completed, new LocalDate(2026, 10, 5), incentive: 50m),   // worked: 100 x 11.5 + 50 = 1200
            Shift(ShiftStatusConstants.Filled, new LocalDate(2026, 10, 20)),                      // booked: 100 x 11.5 = 1150
            Shift(ShiftStatusConstants.Open, new LocalDate(2026, 10, 25)),                        // open: 1150
            Shift(ShiftStatusConstants.Unfilled, new LocalDate(2026, 10, 8)),                     // costs nothing
            Shift(ShiftStatusConstants.Cancelled, new LocalDate(2026, 10, 9)),
        };

        var line = ValueCalculator.Line(Guid.NewGuid(), "ICU", shifts, budget: 3000m);

        Assert.Equal(1200m, line.Worked);
        Assert.Equal(1150m, line.Booked);
        Assert.Equal(1150m, line.Open);
        Assert.Equal(3500m, line.Projected);
        Assert.Equal(116.7m, line.ProjectedPercentOfBudget);
        Assert.True(line.OverBudget);
        Assert.False(ValueCalculator.Line(null, "All", shifts, budget: 3500m).OverBudget);   // exactly on budget is not over
    }

    [Fact]
    public void WithoutABudget_ThereIsNothingToBeOver()
    {
        var line = ValueCalculator.Line(null, "Whole facility", [Shift(ShiftStatusConstants.Open, new LocalDate(2026, 10, 25))], budget: null);

        Assert.Null(line.ProjectedPercentOfBudget);
        Assert.False(line.OverBudget);
    }

    [Fact]
    public void ACancellationFee_CountsAsSpend()
    {
        var shift = Shift(ShiftStatusConstants.Cancelled, new LocalDate(2026, 10, 5)) with { CancellationFees = 75m };

        Assert.Equal(75m, ValueCalculator.Spend(shift));
    }
}
