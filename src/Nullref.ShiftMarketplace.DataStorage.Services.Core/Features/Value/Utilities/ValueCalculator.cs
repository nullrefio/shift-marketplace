using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Utilities;

/// <summary>A baseline row as the calculator sees it.</summary>
public sealed record BaselineFact(DisciplineConstants Discipline, LocalDate EffectiveFrom, decimal HourlyCost);

/// <summary>A month's budget row as the calculator sees it; a null unit is the facility-wide budget.</summary>
public sealed record BudgetFact(Guid? FacilityUnitId, decimal Amount);

/// <summary>
/// Savings against a baseline and spend against a budget (decision P4): pure functions over the analytics facts so each rule is
/// testable by hand. The baseline for a shift is the latest one for its discipline that started on or before the shift's local date. A shift with
/// none is left out of savings and counted, never guessed.
/// </summary>
public static class ValueCalculator
{
    public static BaselineFact? BaselineFor(IReadOnlyCollection<BaselineFact> baselines, DisciplineConstants discipline, LocalDate date)
        => baselines.Where(x => x.Discipline == discipline && x.EffectiveFrom <= date).OrderByDescending(x => x.EffectiveFrom).FirstOrDefault();

    /// <summary>What the facility pays for a shift once worked: bill rate times billed hours, the incentive and any cancellation fees.</summary>
    public static decimal Spend(ShiftFact shift)
        => (shift.WasWorked ? shift.BillRate * shift.BilledHours + shift.IncentiveAmount : 0m) + shift.CancellationFees + shift.PlatformFee;

    public static SavingsPeriodModel Savings(string period, LocalDate from, LocalDate to, IReadOnlyCollection<ShiftFact> shifts, IReadOnlyCollection<BaselineFact> baselines)
    {
        var worked = shifts.Where(x => x.WasWorked && x.LocalDate >= from && x.LocalDate <= to).ToList();
        decimal baselineCost = 0m, billedAgainstBaseline = 0m, poolBaseline = 0m, poolFees = 0m;
        var without = 0;
        foreach (var shift in worked)
        {
            var baseline = BaselineFor(baselines, shift.Discipline, shift.LocalDate);
            if (baseline is null)
            {
                without++;
                continue;
            }

            baselineCost += baseline.HourlyCost * shift.BilledHours;
            // A float pool shift costs the facility the platform fee here (its own staff are paid by the facility, outside this number).
            billedAgainstBaseline += shift.BillRate * shift.BilledHours + shift.PlatformFee;
            if (shift.IsFloatPool)
            {
                poolBaseline += baseline.HourlyCost * shift.BilledHours;
                poolFees += shift.PlatformFee;
            }
        }

        var covered = worked.Count - without > 0;
        return new SavingsPeriodModel
        {
            Period = period,
            From = from,
            To = to,
            BilledHours = Math.Round(worked.Sum(x => x.BilledHours), 2),
            FloatPoolHours = Math.Round(worked.Where(x => x.IsFloatPool).Sum(x => x.BilledHours), 2),
            FloatPoolSavings = covered ? AnalyticsMath.Money(poolBaseline - poolFees) : null,
            Spend = AnalyticsMath.Money(shifts.Where(x => x.LocalDate >= from && x.LocalDate <= to).Sum(Spend)),
            BaselineCost = covered ? AnalyticsMath.Money(baselineCost) : null,
            Savings = covered ? AnalyticsMath.Money(baselineCost - billedAgainstBaseline) : null,
            ShiftsWithoutBaseline = without,
        };
    }

    /// <summary>Disciplines with a worked shift in the list and no baseline covering it.</summary>
    public static List<DisciplineConstants> DisciplinesWithoutBaseline(IReadOnlyCollection<ShiftFact> shifts, IReadOnlyCollection<BaselineFact> baselines)
        => shifts.Where(x => x.WasWorked && BaselineFor(baselines, x.Discipline, x.LocalDate) is null)
            .Select(x => x.Discipline).Distinct().OrderBy(x => x).ToList();

    /// <summary>A shift's cost if filled: its bill rate over the scheduled hours plus the incentive. Used for booked and open shifts.</summary>
    public static decimal PlannedCost(ShiftFact shift) => shift.BillRate * shift.ScheduledHours + shift.IncentiveAmount;

    /// <summary>One budget line: worked, booked and open spend for the shifts given, the projection and whether it is over.</summary>
    public static BudgetLineModel Line(Guid? unitId, string name, IReadOnlyCollection<ShiftFact> shifts, decimal? budget)
    {
        var worked = shifts.Sum(Spend);
        var booked = shifts.Where(x => x.Status is ShiftStatusConstants.Filled or ShiftStatusConstants.InProgress).Sum(PlannedCost);
        var open = shifts.Where(x => x.Status == ShiftStatusConstants.Open).Sum(PlannedCost);
        var projected = worked + booked + open;
        return new BudgetLineModel
        {
            FacilityUnitId = unitId,
            Name = name,
            Budget = budget,
            Worked = AnalyticsMath.Money(worked),
            Booked = AnalyticsMath.Money(booked),
            Open = AnalyticsMath.Money(open),
            Projected = AnalyticsMath.Money(projected),
            ProjectedPercentOfBudget = budget is > 0 ? AnalyticsMath.Percent(projected, budget.Value) : null,
            OverBudget = budget is not null && projected > budget,
        };
    }

    public static LocalDate MonthStart(LocalDate date) => new(date.Year, date.Month, 1);

    public static LocalDate QuarterStart(LocalDate date) => new(date.Year, (date.Month - 1) / 3 * 3 + 1, 1);
}
