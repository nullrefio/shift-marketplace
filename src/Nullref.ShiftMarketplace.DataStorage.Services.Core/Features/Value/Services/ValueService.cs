using NodaTime;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Services;

public interface IValueService
{
    [QueryMethod]
    Task<FacilityValueModel> GetFacility(Guid facilityId);
    [QueryMethod]
    Task<BudgetWarningModel> GetBudgetCheck(Guid facilityId, BudgetCheckFilterModel check);
    [QueryMethod]
    Task<List<BaselineModel>> ListBaselines(Guid facilityId);
    [CommandMethod]
    Task<BaselineModel> SaveBaseline(Guid facilityId, SaveBaselineModel model);
    [CommandMethod]
    Task DeleteBaseline(Guid facilityId, Guid baselineId);
    [QueryMethod]
    Task<List<BudgetModel>> ListBudgets(Guid facilityId, int year);
    [CommandMethod]
    Task<BudgetModel> SaveBudget(Guid facilityId, SaveBudgetModel model);
    [CommandMethod]
    Task DeleteBudget(Guid facilityId, Guid budgetId);

    // Internal (no CQRS attribute): the business review reuses the same savings and budget numbers, so the two pages cannot disagree.
    Task<List<BaselineFact>> LoadBaselines(Guid facilityId);
    Task<List<BudgetLineModel>> BudgetLines(Guid facilityId, LocalDate month, List<ShiftFact> monthShifts);
}

/// <summary>
/// The facility's value picture: savings against the baseline the facility entered, spend against its monthly budget with
/// a projected month-end, and the health numbers (fill, speed, favourites, reliability) for the quarter. Reading needs <c>ValueView</c> and a facility the
/// caller may see (another facility is a 404). Baselines are agency business (<c>BaselineManage</c>); budgets can also be set by the facility
/// manager (<c>BudgetManage</c>) for their own facility.
/// </summary>
[ScopedLifetime]
public class ValueService : ServiceBase, IValueService
{
    private readonly IAnalyticsFactSource _facts;

    public ValueService(IServiceConfiguration serviceConfiguration, IAnalyticsFactSource facts)
        : base(serviceConfiguration)
    {
        _facts = facts.ThrowIfArgumentNull();
    }

    public async Task<FacilityValueModel> GetFacility(Guid facilityId)
    {
        await RequirePermission(PermissionConstants.ValueView);
        var facility = await GetVisibleFacility(facilityId);
        var today = LocalToday(facility);
        var yearStart = new LocalDate(today.Year, 1, 1);
        var monthStart = ValueCalculator.MonthStart(today);
        var quarterStart = ValueCalculator.QuarterStart(today);
        var monthEnd = monthStart.PlusMonths(1).PlusDays(-1);

        var baselines = await LoadBaselines(facilityId);
        // One load covers the year and the month ahead: savings need the year to date, the budget needs the rest of this month.
        var shifts = await _facts.LoadShifts(yearStart, monthEnd, facilityId);

        var monthShifts = shifts.Where(x => x.LocalDate >= monthStart && x.LocalDate <= monthEnd).ToList();
        var quarterShifts = shifts.Where(x => x.LocalDate >= quarterStart && x.LocalDate <= today).ToList();
        var bookings = await _facts.LoadBookings(quarterShifts.Select(x => x.ShiftId).ToList());
        var favourites = (await _context.FacilityFavorite.AsNoTracking().Where(x => x.FacilityId == facilityId).Select(x => x.ClinicianId).ToListAsync()).ToHashSet();
        var completed = bookings.Where(x => x.Status == BookingStatusConstants.Completed).ToList();
        var totalHours = completed.Sum(x => x.GrossHours);

        return new FacilityValueModel
        {
            FacilityId = facility.Id,
            FacilityName = facility.Name,
            AsOf = today,
            Savings =
            [
                ValueCalculator.Savings("Month", monthStart, today, shifts, baselines),
                ValueCalculator.Savings("Quarter", quarterStart, today, shifts, baselines),
                ValueCalculator.Savings("YearToDate", yearStart, today, shifts, baselines),
            ],
            DisciplinesWithoutBaseline = ValueCalculator.DisciplinesWithoutBaseline(shifts.Where(x => x.LocalDate <= today).ToList(), baselines),
            Budget = await BudgetLines(facilityId, monthStart, monthShifts),
            FillRate = FillRateCalculator.Summarise("Quarter", "This quarter", quarterShifts),
            MedianHoursToFill = TimeToFillCalculator.Distribution("Quarter", "This quarter", quarterShifts).MedianHours,
            FavouriteHoursPercent = totalHours == 0 ? null : AnalyticsMath.Percent(completed.Where(x => favourites.Contains(x.ClinicianId)).Sum(x => x.GrossHours), totalHours),
            Reliability = ReliabilityCalculator.Summarise("Quarter", "This quarter", bookings),
        };
    }

    public async Task<BudgetWarningModel> GetBudgetCheck(Guid facilityId, BudgetCheckFilterModel check)
    {
        check.Validate();
        await RequirePermission(PermissionConstants.ShiftPost);
        var facility = await GetVisibleFacility(facilityId);
        var unit = await _context.FacilityUnit.AsNoTracking().FirstOrDefaultAsync(x => x.Id == check.FacilityUnitId && x.FacilityId == facilityId)
            .ThrowIfNotFoundAsync(nameof(_context.FacilityUnit));

        var month = ValueCalculator.MonthStart(check.Start.Date);
        var budget = await _context.FacilityBudget.AsNoTracking()
            .FirstOrDefaultAsync(x => x.FacilityId == facilityId && x.FacilityUnitId == unit.Id && x.Month == month.ToDateOnly());
        if (budget is null)
            return new BudgetWarningModel { HasBudget = false, UnitName = unit.Name, Month = month };

        var date = check.Start.Date.ToDateOnly();
        var shiftType = Shift.Services.ShiftService.ShiftTypeOf(check.Start.TimeOfDay);
        var card = await _context.RateCard.AsNoTracking()
            .Where(x => x.FacilityId == facilityId && x.Discipline == check.Discipline && x.ShiftType == shiftType
                && x.EffectiveFrom <= date && (x.EffectiveTo == null || x.EffectiveTo >= date))
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync();
        if (card is null)
            return new BudgetWarningModel { HasBudget = true, UnitName = unit.Name, Month = month, Budget = budget.Amount };

        var zone = DateTimeZoneProviders.Tzdb[facility.TimeZoneId];
        var hours = (decimal)(check.End.InZoneLeniently(zone).ToInstant() - check.Start.InZoneLeniently(zone).ToInstant()).TotalHours - check.UnpaidBreakMinutes / 60m;
        var thisPost = AnalyticsMath.Money(Math.Max(0m, card.BillRate * hours + check.IncentiveAmount) * check.Shifts);

        var monthShifts = (await _facts.LoadShifts(month, month.PlusMonths(1).PlusDays(-1), facilityId)).Where(x => x.FacilityUnitId == unit.Id).ToList();
        var projected = ValueCalculator.Line(unit.Id, unit.Name, monthShifts, budget.Amount).Projected;
        return new BudgetWarningModel
        {
            HasBudget = true,
            WouldExceed = projected + thisPost > budget.Amount,
            UnitName = unit.Name,
            Month = month,
            Budget = budget.Amount,
            Projected = projected,
            ThisPost = thisPost,
            After = projected + thisPost,
        };
    }

    public async Task<List<BaselineModel>> ListBaselines(Guid facilityId)
    {
        await RequirePermission(PermissionConstants.ValueView);
        await GetVisibleFacility(facilityId);
        var items = await _context.FacilityCostBaseline.AsNoTracking().Where(x => x.FacilityId == facilityId)
            .OrderBy(x => x.Discipline).ThenByDescending(x => x.EffectiveFrom).ToListAsync();
        return items.Select(x => x.ToModel()).ToList();
    }

    public async Task<BaselineModel> SaveBaseline(Guid facilityId, SaveBaselineModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.BaselineManage);
        await GetVisibleFacility(facilityId);

        var from = model.EffectiveFrom.ToDateOnly();
        var entity = await _context.FacilityCostBaseline.FirstOrDefaultAsync(x => x.FacilityId == facilityId && x.Discipline == model.Discipline && x.EffectiveFrom == from);
        if (entity is null)
        {
            entity = new DbEntity.FacilityCostBaseline { FacilityId = facilityId, Discipline = model.Discipline, EffectiveFrom = from };
            _context.AddItem(entity);
        }

        entity.HourlyCost = model.HourlyCost;
        entity.Label = model.Label;
        await _context.SaveChangesAsync();
        return entity.ToModel();
    }

    public async Task DeleteBaseline(Guid facilityId, Guid baselineId)
    {
        await RequirePermission(PermissionConstants.BaselineManage);
        await GetVisibleFacility(facilityId);
        var entity = await _context.FacilityCostBaseline.FirstOrDefaultAsync(x => x.Id == baselineId && x.FacilityId == facilityId)
            .ThrowIfNotFoundAsync(nameof(_context.FacilityCostBaseline));
        _context.FacilityCostBaseline.Remove(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<List<BudgetModel>> ListBudgets(Guid facilityId, int year)
    {
        await RequirePermission(PermissionConstants.ValueView);
        await GetVisibleFacility(facilityId);
        var from = new DateOnly(year, 1, 1);
        var to = new DateOnly(year, 12, 1);
        var items = await _context.FacilityBudget.AsNoTracking().Include(x => x.FacilityUnit)
            .Where(x => x.FacilityId == facilityId && x.Month >= from && x.Month <= to)
            .OrderBy(x => x.Month).ThenBy(x => x.FacilityUnit!.Name)
            .ToListAsync();
        return items.Select(x => x.ToModel()).ToList();
    }

    public async Task<BudgetModel> SaveBudget(Guid facilityId, SaveBudgetModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.BudgetManage);
        await GetVisibleFacility(facilityId);
        if (model.FacilityUnitId is { } unitId
            && !await _context.FacilityUnit.AnyAsync(x => x.Id == unitId && x.FacilityId == facilityId))
            throw new EntityNotFoundException(nameof(_context.FacilityUnit));

        // A null unit is not unique to the database, so the facility-wide row is found here.
        var month = ValueCalculator.MonthStart(model.Month).ToDateOnly();
        var entity = await _context.FacilityBudget.Include(x => x.FacilityUnit)
            .FirstOrDefaultAsync(x => x.FacilityId == facilityId && x.FacilityUnitId == model.FacilityUnitId && x.Month == month);
        if (entity is null)
        {
            entity = new DbEntity.FacilityBudget { FacilityId = facilityId, FacilityUnitId = model.FacilityUnitId, Month = month };
            _context.AddItem(entity);
        }

        entity.Amount = model.Amount;
        await _context.SaveChangesAsync();
        if (entity.FacilityUnitId is not null && entity.FacilityUnit is null)
            entity.FacilityUnit = await _context.FacilityUnit.AsNoTracking().FirstAsync(x => x.Id == entity.FacilityUnitId);
        return entity.ToModel();
    }

    public async Task DeleteBudget(Guid facilityId, Guid budgetId)
    {
        await RequirePermission(PermissionConstants.BudgetManage);
        await GetVisibleFacility(facilityId);
        var entity = await _context.FacilityBudget.FirstOrDefaultAsync(x => x.Id == budgetId && x.FacilityId == facilityId)
            .ThrowIfNotFoundAsync(nameof(_context.FacilityBudget));
        _context.FacilityBudget.Remove(entity);
        await _context.SaveChangesAsync();
    }

    private LocalDate LocalToday(DbEntity.Facility facility)
        => _dateService.CurrentDate.ToLocalDateTime().Date;

    public async Task<List<BaselineFact>> LoadBaselines(Guid facilityId)
        => (await _context.FacilityCostBaseline.AsNoTracking().Where(x => x.FacilityId == facilityId).ToListAsync())
            .Select(x => new BaselineFact(x.Discipline, LocalDate.FromDateOnly(x.EffectiveFrom), x.HourlyCost)).ToList();

    /// <summary>The whole-facility line, then one line per unit that has a budget or any shift this month.</summary>
    public async Task<List<BudgetLineModel>> BudgetLines(Guid facilityId, LocalDate month, List<ShiftFact> monthShifts)
    {
        var monthDate = month.ToDateOnly();
        var budgets = await _context.FacilityBudget.AsNoTracking().Where(x => x.FacilityId == facilityId && x.Month == monthDate).ToListAsync();
        var units = await _context.FacilityUnit.AsNoTracking().Where(x => x.FacilityId == facilityId && x.IsActive).OrderBy(x => x.Name).ToListAsync();

        var lines = new List<BudgetLineModel>
        {
            ValueCalculator.Line(null, "Whole facility", monthShifts, budgets.FirstOrDefault(x => x.FacilityUnitId == null)?.Amount),
        };
        foreach (var unit in units)
        {
            var unitShifts = monthShifts.Where(x => x.FacilityUnitId == unit.Id).ToList();
            var budget = budgets.FirstOrDefault(x => x.FacilityUnitId == unit.Id)?.Amount;
            if (unitShifts.Count > 0 || budget is not null)
                lines.Add(ValueCalculator.Line(unit.Id, unit.Name, unitShifts, budget));
        }

        return lines;
    }


}
