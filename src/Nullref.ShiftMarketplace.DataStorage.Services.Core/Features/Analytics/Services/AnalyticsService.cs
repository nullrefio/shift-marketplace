using NodaTime;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Utilities;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Services;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Utilities;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Services;

public interface IAnalyticsService
{
    [QueryMethod]
    Task<FinancialReportModel> GetFinancials(AnalyticsFilterModel filter);
    [QueryMethod]
    Task<FillRateReportModel> GetFillRate(AnalyticsFilterModel filter);
    [QueryMethod]
    Task<TimeToFillReportModel> GetTimeToFill(AnalyticsFilterModel filter);
    [QueryMethod]
    Task<IncentiveEffectReportModel> GetIncentiveEffect(AnalyticsFilterModel filter);
    [QueryMethod]
    Task<ReliabilityReportModel> GetReliability(AnalyticsFilterModel filter);
    [QueryMethod]
    Task<UnmetDemandReportModel> GetUnmetDemand(AnalyticsFilterModel filter);
    [QueryMethod]
    Task<SupplyDepthReportModel> GetSupplyDepth(AnalyticsFilterModel filter);
    [QueryMethod]
    Task<OfferFunnelReportModel> GetOfferFunnel(AnalyticsFilterModel filter);
    [QueryMethod]
    Task<EscalationFillReportModel> GetEscalationFill(AnalyticsFilterModel filter);
    [QueryMethod]
    Task<ClinicianPoolReportModel> GetClinicianPool(AnalyticsFilterModel filter);
}

/// <summary>
/// The agency's and the facility's numbers: thin methods that settle who is asking and for which facility, load the
/// facts, and hand them to the pure calculators in <c>Utilities</c>. Agency staff with <c>AnalyticsView</c> see every facility or one they pick;
/// a facility user always gets their own facility (asking for another is a 404). Pay cost and margin are filled in only for a caller who holds
/// <c>MarginView</c>; everyone else gets null, so the figures are not merely hidden on screen. Each report loads the period's rows into memory,
/// which is fine at six months of one agency's volume and is recorded as a gap in <c>AGENTS.md</c>.
/// </summary>
[ScopedLifetime]
public class AnalyticsService : ServiceBase, IAnalyticsService
{
    private const int LiveShiftLimit = 100;

    private readonly IAnalyticsFactSource _facts;
    private readonly IEligibilityService _eligibility;

    public AnalyticsService(IServiceConfiguration serviceConfiguration, IAnalyticsFactSource facts, IEligibilityService eligibility)
        : base(serviceConfiguration)
    {
        _facts = facts.ThrowIfArgumentNull();
        _eligibility = eligibility.ThrowIfArgumentNull();
    }

    public async Task<FinancialReportModel> GetFinancials(AnalyticsFilterModel filter)
    {
        var (caller, shifts) = await Load(filter);
        return FinancialCalculator.Report(shifts, filter.GroupBy, RolePermissions.Has(caller.Role, PermissionConstants.MarginView));
    }

    public async Task<FillRateReportModel> GetFillRate(AnalyticsFilterModel filter)
    {
        var (_, shifts) = await Load(filter);
        return FillRateCalculator.Report(shifts, filter.GroupBy);
    }

    public async Task<TimeToFillReportModel> GetTimeToFill(AnalyticsFilterModel filter)
    {
        var (_, shifts) = await Load(filter);
        return TimeToFillCalculator.Report(shifts);
    }

    public async Task<IncentiveEffectReportModel> GetIncentiveEffect(AnalyticsFilterModel filter)
    {
        var (_, shifts) = await Load(filter);
        return IncentiveEffectCalculator.Report(shifts, filter.GroupBy);
    }

    public async Task<ReliabilityReportModel> GetReliability(AnalyticsFilterModel filter)
    {
        var (caller, shifts) = await Load(filter);
        // Naming clinicians is agency staff's business; a facility user sees its own reliability by facility only.
        if (filter.GroupBy == AnalyticsGroupByConstants.Clinician && !RolePermissions.Has(caller.Role, PermissionConstants.ClinicianView))
            throw new ForbiddenException();
        return ReliabilityCalculator.Report(await _facts.LoadBookings(shifts.Select(x => x.ShiftId).ToList()), filter.GroupBy);
    }

    public async Task<UnmetDemandReportModel> GetUnmetDemand(AnalyticsFilterModel filter)
    {
        var (_, shifts) = await Load(filter);
        return UnmetDemandCalculator.Report(shifts);
    }

    public async Task<SupplyDepthReportModel> GetSupplyDepth(AnalyticsFilterModel filter)
    {
        var (_, shifts) = await Load(filter);
        var facilityId = await ScopedFacilityId(filter);
        var thin = await LiveThinShifts(facilityId);
        return new SupplyDepthReportModel
        {
            Threshold = SupplyDepthCalculator.Threshold,
            OpenShiftsChecked = thin.Checked,
            Thin = thin.Thin,
            History = SupplyDepthCalculator.History(shifts),
        };
    }

    public async Task<OfferFunnelReportModel> GetOfferFunnel(AnalyticsFilterModel filter)
    {
        var (_, shifts) = await Load(filter);
        return OfferFunnelCalculator.Report(await _facts.LoadOffers(shifts), filter.GroupBy);
    }

    public async Task<EscalationFillReportModel> GetEscalationFill(AnalyticsFilterModel filter)
    {
        var (_, shifts) = await Load(filter);
        return EscalationFillCalculator.Report(await _facts.LoadEscalationFills(shifts));
    }

    public async Task<ClinicianPoolReportModel> GetClinicianPool(AnalyticsFilterModel filter)
    {
        filter.Validate();
        await RequirePermission(PermissionConstants.AnalyticsView);
        var facilityId = await ScopedFacilityId(filter);
        var asOf = filter.To.PlusDays(1).AtStartOfDayInZone(DateTimeZone.Utc).ToDateTimeUtc();
        var from = filter.From.AtStartOfDayInZone(DateTimeZone.Utc).ToDateTimeUtc();
        return ClinicianPoolCalculator.Report(await _facts.LoadPool(facilityId, asOf), asOf, from);
    }

    /// <summary>The facility a report is about: the caller's own for a facility user, otherwise the one asked for (404 if it is not visible) or null for all.</summary>
    private async Task<Guid?> ScopedFacilityId(AnalyticsFilterModel filter)
    {
        var caller = await RequirePermission(PermissionConstants.AnalyticsView);
        if (RolePermissions.IsFacilityUser(caller.Role))
        {
            var own = await GetCallerFacilityId() ?? throw new ForbiddenException();
            if (filter.FacilityId is not null && filter.FacilityId != own)
                throw new EntityNotFoundException(nameof(_context.Facility));
            return own;
        }

        if (filter.FacilityId is null)
            return null;
        await GetVisibleFacility(filter.FacilityId.Value);
        return filter.FacilityId;
    }

    private async Task<(DbEntity.AppUser Caller, List<ShiftFact> Shifts)> Load(AnalyticsFilterModel filter)
    {
        filter.Validate();
        var caller = await RequirePermission(PermissionConstants.AnalyticsView);
        var facilityId = await ScopedFacilityId(filter);
        return (caller, await _facts.LoadShifts(filter.From, filter.To, facilityId));
    }

    /// <summary>Open shifts that have not started, soonest first, that fewer than the threshold of clinicians could take today.</summary>
    private async Task<(int Checked, List<ThinShiftModel> Thin)> LiveThinShifts(Guid? facilityId)
    {
        var now = _dateService.CurrentDate;
        var open = await _context.Shift.AsNoTracking().WithFacilityAndUnit()
            .Where(x => x.Status == ShiftStatusConstants.Open && x.StartTimestamp > now && (facilityId == null || x.FacilityId == facilityId))
            .OrderBy(x => x.StartTimestamp)
            .Take(LiveShiftLimit)
            .ToListAsync();

        var pools = (await _context.Clinician.AsNoTracking().Where(x => x.IsActive).Select(x => new { x.Id, x.Discipline }).ToListAsync())
            .GroupBy(x => x.Discipline).ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());

        var thin = new List<ThinShiftModel>();
        foreach (var shift in open)
        {
            var pool = pools.TryGetValue(shift.Discipline, out var ids) ? ids : [];
            var count = pool.Count == 0 ? 0 : (await _eligibility.EvaluateMany(shift, pool)).Values.Count(x => x.IsEligible);
            if (count >= SupplyDepthCalculator.Threshold)
                continue;
            thin.Add(new ThinShiftModel
            {
                ShiftId = shift.Id,
                FacilityName = shift.Facility.Name,
                Discipline = shift.Discipline,
                Start = shift.StartTimestamp.ToLocalDateTime(),
                EligibleCount = count,
            });
        }

        return (open.Count, thin.OrderBy(x => x.EligibleCount).ThenBy(x => x.Start).ToList());
    }
}
