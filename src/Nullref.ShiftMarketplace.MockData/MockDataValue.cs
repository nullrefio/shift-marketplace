
namespace Nullref.ShiftMarketplace.MockData;

public sealed partial class MockDataGenerator
{
    /// <summary>
    /// Savings baselines and budgets (decision P4). Every facility gets an agency-rate baseline for each discipline from the start of the
    /// history, with a rise partway through and an overtime figure for one discipline, so savings differ before and after the change. Budgets come after
    /// the shifts exist: each unit and facility, each month from the start of history to next month, is set a little above what its shifts cost, and
    /// one unit's budget for the current month is set below, so the over-budget warning and the projection both have something to show.
    /// </summary>
    private async Task SeedValue(DateTime today)
    {
        var historyStart = HistoryStart(today);
        var change = new DateOnly(historyStart.Year, historyStart.Month, 1).AddMonths(3);
        var facilities = await _context.Facility.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        var rates = await _context.RateCard.AsNoTracking().Where(x => x.ShiftType == ShiftTypeConstants.Day).ToListAsync();
        var from = new DateOnly(historyStart.Year, historyStart.Month, 1);

        foreach (var (facility, index) in facilities.Select((f, i) => (f, i)))
            foreach (var discipline in new[] { DisciplineConstants.RegisteredNurse, DisciplineConstants.LicensedPracticalNurse, DisciplineConstants.RespiratoryTherapist, DisciplineConstants.PhysicalTherapist })
            {
                var bill = rates.FirstOrDefault(x => x.FacilityId == facility.Id && x.Discipline == discipline)?.BillRate ?? 70m;
                var overtime = discipline == DisciplineConstants.LicensedPracticalNurse;
                var factor = overtime ? 1.18m : 1.26m + (index % 3) * 0.03m;
                _context.AddItem(new FacilityCostBaseline
                {
                    FacilityId = facility.Id, Discipline = discipline, EffectiveFrom = from, HourlyCost = Math.Round(bill * factor, 2), Label = overtime ? "Overtime" : "Agency rate",
                });
                _context.AddItem(new FacilityCostBaseline
                {
                    FacilityId = facility.Id, Discipline = discipline, EffectiveFrom = change, HourlyCost = Math.Round(bill * (factor + 0.04m), 2), Label = overtime ? "Overtime" : "Agency rate",
                });
            }

        await _context.SaveChangesAsync();

        var shifts = await _context.Shift.AsNoTracking()
            .Where(x => x.Status == ShiftStatusConstants.Completed || x.Status == ShiftStatusConstants.Filled || x.Status == ShiftStatusConstants.InProgress || x.Status == ShiftStatusConstants.Open)
            .Select(x => new { x.FacilityId, x.FacilityUnitId, x.StartTimestamp, x.EndTimestamp, x.UnpaidBreakMinutes, x.BillRate, x.IncentiveAmount, x.TimeZoneId })
            .ToListAsync();
        var spend = shifts
            .Select(x =>
            {
                var local = NodaTime.Instant.FromDateTimeUtc(DateTime.SpecifyKind(x.StartTimestamp, DateTimeKind.Utc)).InZone(NodaTime.DateTimeZoneProviders.Tzdb[x.TimeZoneId]).Date;
                var hours = Math.Max(0m, (decimal)(x.EndTimestamp - x.StartTimestamp).TotalHours - x.UnpaidBreakMinutes / 60m);
                return (x.FacilityId, x.FacilityUnitId, Month: new DateOnly(local.Year, local.Month, 1), Cost: x.BillRate * hours + x.IncentiveAmount);
            })
            .ToList();

        var nextMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(1);
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        // The unit that spends most this month gets the tight budget.
        var tightUnit = spend.Where(x => x.Month == thisMonth).GroupBy(x => x.FacilityUnitId).OrderByDescending(g => g.Sum(x => x.Cost)).Select(g => (Guid?)g.Key).FirstOrDefault();

        foreach (var group in spend.GroupBy(x => (x.FacilityId, x.FacilityUnitId, x.Month)))
        {
            var cost = group.Sum(x => x.Cost);
            var amount = Math.Ceiling(cost * (group.Key.Month == thisMonth && group.Key.FacilityUnitId == tightUnit ? 0.9m : 1.1m) / 100m) * 100m;
            if (amount > 0 && group.Key.Month <= nextMonth)
                _context.AddItem(new FacilityBudget { FacilityId = group.Key.FacilityId, FacilityUnitId = group.Key.FacilityUnitId, Month = group.Key.Month, Amount = amount });
        }

        foreach (var group in spend.GroupBy(x => (x.FacilityId, x.Month)))
            if (group.Key.Month <= nextMonth)
                _context.AddItem(new FacilityBudget { FacilityId = group.Key.FacilityId, FacilityUnitId = null, Month = group.Key.Month, Amount = Math.Ceiling(group.Sum(x => x.Cost) * 1.1m / 100m) * 100m });

        await _context.SaveChangesAsync();
    }
}
