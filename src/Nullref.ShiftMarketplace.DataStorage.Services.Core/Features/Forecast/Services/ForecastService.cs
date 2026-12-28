using NodaTime;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Forecast.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Forecast.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Forecast.Services;

public interface IForecastService
{
    [QueryMethod]
    Task<FacilityForecastModel> GetFacility(Guid facilityId);
    [QueryMethod]
    Task<AgencyForecastModel> GetAgency();
}

/// <summary>
/// Demand forecast. A facility user who can post sees their own facility's next four weeks by unit type, day and shift type;
/// agency staff with <c>AnalyticsView</c> see demand against clinician supply by discipline and shift type across every facility.
/// </summary>
[ScopedLifetime]
public class ForecastService : ServiceBase, IForecastService
{
    private readonly IAnalyticsFactSource _facts;

    public ForecastService(IServiceConfiguration serviceConfiguration, IAnalyticsFactSource facts)
        : base(serviceConfiguration)
    {
        _facts = facts.ThrowIfArgumentNull();
    }

    public async Task<FacilityForecastModel> GetFacility(Guid facilityId)
    {
        await RequirePermission(PermissionConstants.ShiftPost);
        var facility = await GetVisibleFacility(facilityId);
        var asOf = _dateService.CurrentDate.ToLocalDateTime().Date;
        var facts = await Load(asOf, facilityId);

        var cells = ForecastCalculator.Project(facts, asOf, x => $"{(int)x.UnitType}|{(int)x.ShiftType}", x => (int)x.DayOfWeek);
        var weeks = Enumerable.Range(0, ForecastCalculator.ForecastWeeks).Select(i => ForecastCalculator.FirstForecastWeek(asOf).PlusWeeks(i)).Select(week => new ForecastWeekModel
        {
            WeekStart = week,
            Rows = cells.Where(c => c.WeekStart == week && c.Expected >= 0.25m)
                .Select(c =>
                {
                    var parts = c.Key.Split('|');
                    return new ForecastRowModel
                    {
                        UnitType = (UnitTypeConstants)int.Parse(parts[0]), ShiftType = (ShiftTypeConstants)int.Parse(parts[1]), DayOfWeek = (DayOfWeekConstants)c.Slot,
                        Date = week.PlusDays(c.Slot - 1), Expected = c.Expected, Low = c.Low, High = c.High,
                    };
                })
                .OrderBy(r => r.Date).ThenBy(r => r.UnitType).ThenBy(r => r.ShiftType).ToList(),
        }).ToList();
        foreach (var w in weeks)
            w.ExpectedShifts = w.Rows.Sum(r => r.Expected);

        return new FacilityForecastModel
        {
            FacilityId = facilityId, AsOf = asOf, HistoryWeeks = ForecastCalculator.HistoryWeeksAvailable(facts, asOf),
            UsesLastYear = ForecastCalculator.LastYearAvailable(facts, asOf), Weeks = weeks,
        };
    }

    public async Task<AgencyForecastModel> GetAgency()
    {
        var caller = await RequirePermission(PermissionConstants.AnalyticsView);
        if (RolePermissions.IsFacilityUser(caller.Role))
            throw new ForbiddenException();
        var asOf = _dateService.CurrentDate.ToLocalDateTime().Date;
        var facts = await Load(asOf, null);

        var cells = ForecastCalculator.Project(facts, asOf, x => $"{(int)x.Discipline}|{(int)x.ShiftType}", _ => 0);
        var capacity = ForecastCalculator.PeakFilledPerWeek(facts, asOf, x => $"{(int)x.Discipline}|{(int)x.ShiftType}");
        var weeks = Enumerable.Range(0, ForecastCalculator.ForecastWeeks).Select(i => ForecastCalculator.FirstForecastWeek(asOf).PlusWeeks(i)).Select(week => new AgencyForecastWeekModel
        {
            WeekStart = week,
            Rows = cells.Where(c => c.WeekStart == week && c.Expected >= 0.5m)
                .Select(c =>
                {
                    var parts = c.Key.Split('|');
                    var cap = capacity.GetValueOrDefault(c.Key);
                    return new AgencyForecastRowModel
                    {
                        Discipline = (DisciplineConstants)int.Parse(parts[0]), ShiftType = (ShiftTypeConstants)int.Parse(parts[1]), Expected = c.Expected, Low = c.Low, High = c.High,
                        Capacity = cap, Shortfall = Math.Max(0, (int)Math.Round(c.Expected, MidpointRounding.AwayFromZero) - cap),
                    };
                })
                .OrderByDescending(r => r.Shortfall).ThenBy(r => r.Discipline).ThenBy(r => r.ShiftType).ToList(),
        }).ToList();
        foreach (var w in weeks)
            w.Shortfall = w.Rows.Sum(r => r.Shortfall);

        return new AgencyForecastModel
        {
            AsOf = asOf, HistoryWeeks = ForecastCalculator.HistoryWeeksAvailable(facts, asOf),
            UsesLastYear = ForecastCalculator.LastYearAvailable(facts, asOf), Weeks = weeks,
        };
    }

    /// <summary>Everything that counts as demand: every non-draft shift in the 12 weeks before this one, and a year back for the seasonal blend.</summary>
    private async Task<List<ShiftFact>> Load(LocalDate asOf, Guid? facilityId)
        => await _facts.LoadShifts(ForecastCalculator.MondayOf(asOf).PlusWeeks(-52 - 2), asOf, facilityId);
}
