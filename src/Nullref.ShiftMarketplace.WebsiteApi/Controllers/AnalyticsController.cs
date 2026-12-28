using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Analytics.Queries;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Forecast.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Forecast.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Revenue, margin, fill rate, time to fill and the other business numbers")]
public class AnalyticsController : AppControllerBase
{
    public AnalyticsController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "analytics";
    internal const string FinancialsPath = "financials";
    internal const string FillRatePath = "fill-rate";
    internal const string TimeToFillPath = "time-to-fill";
    internal const string IncentiveEffectPath = "incentive-effect";
    internal const string ReliabilityPath = "reliability";
    internal const string UnmetDemandPath = "unmet-demand";
    internal const string SupplyDepthPath = "supply-depth";
    internal const string OfferFunnelPath = "offer-funnel";
    internal const string EscalationFillPath = "escalation-fill";
    internal const string ClinicianPoolPath = "clinician-pool";
    internal const string ForecastPath = "forecast";

    [HttpGet(FinancialsPath)]
    [HasPermission(PermissionConstants.AnalyticsView)]
    [SwaggerOperation(Summary = "Revenue, pay cost, margin and missed revenue by month, facility, discipline, unit type or shift type; pay cost and margin only for callers who may see them")]
    public async Task<ActionResult<FinancialReportModel>> GetFinancials([FromQuery, Required] AnalyticsFilterModel filter)
        => Ok(await _mediator.Send(new GetFinancialsAnalyticsQuery(filter)));

    [HttpGet(FillRatePath)]
    [HasPermission(PermissionConstants.AnalyticsView)]
    [SwaggerOperation(Summary = "Fill rate, cut by facility (the default), month, discipline, unit type, shift type or lead time")]
    public async Task<ActionResult<FillRateReportModel>> GetFillRate([FromQuery, Required] AnalyticsFilterModel filter)
        => Ok(await _mediator.Send(new GetFillRateAnalyticsQuery(filter)));

    [HttpGet(TimeToFillPath)]
    [HasPermission(PermissionConstants.AnalyticsView)]
    [SwaggerOperation(Summary = "Time from posting to the first booking: median, 75th and 90th percentile and a histogram, overall and by lead time and shift type")]
    public async Task<ActionResult<TimeToFillReportModel>> GetTimeToFill([FromQuery, Required] AnalyticsFilterModel filter)
        => Ok(await _mediator.Send(new GetTimeToFillAnalyticsQuery(filter)));

    [HttpGet(IncentiveEffectPath)]
    [HasPermission(PermissionConstants.AnalyticsView)]
    [SwaggerOperation(Summary = "Fill rate and time to fill with and without an incentive, within the same lead-time bucket")]
    public async Task<ActionResult<IncentiveEffectReportModel>> GetIncentiveEffect([FromQuery, Required] AnalyticsFilterModel filter)
        => Ok(await _mediator.Send(new GetIncentiveEffectAnalyticsQuery(filter)));

    [HttpGet(ReliabilityPath)]
    [HasPermission(PermissionConstants.AnalyticsView)]
    [SwaggerOperation(Summary = "No-show, late-cancel and late-check-in rates by facility, or by clinician for agency staff")]
    public async Task<ActionResult<ReliabilityReportModel>> GetReliability([FromQuery, Required] AnalyticsFilterModel filter)
        => Ok(await _mediator.Send(new GetReliabilityAnalyticsQuery(filter)));

    [HttpGet(UnmetDemandPath)]
    [HasPermission(PermissionConstants.AnalyticsView)]
    [SwaggerOperation(Summary = "Unfilled shifts and the revenue they left behind, by unit type, day of week and shift type")]
    public async Task<ActionResult<UnmetDemandReportModel>> GetUnmetDemand([FromQuery, Required] AnalyticsFilterModel filter)
        => Ok(await _mediator.Send(new GetUnmetDemandAnalyticsQuery(filter)));

    [HttpGet(SupplyDepthPath)]
    [HasPermission(PermissionConstants.AnalyticsView)]
    [SwaggerOperation(Summary = "Open shifts with too few eligible clinicians right now, and how supply at posting time relates to filling")]
    public async Task<ActionResult<SupplyDepthReportModel>> GetSupplyDepth([FromQuery, Required] AnalyticsFilterModel filter)
        => Ok(await _mediator.Send(new GetSupplyDepthAnalyticsQuery(filter)));

    [HttpGet(OfferFunnelPath)]
    [HasPermission(PermissionConstants.AnalyticsView)]
    [SwaggerOperation(Summary = "Offered, viewed, claimed or requested, booked and worked, by facility, discipline or channel")]
    public async Task<ActionResult<OfferFunnelReportModel>> GetOfferFunnel([FromQuery, Required] AnalyticsFilterModel filter)
        => Ok(await _mediator.Send(new GetOfferFunnelAnalyticsQuery(filter)));

    [HttpGet(EscalationFillPath)]
    [HasPermission(PermissionConstants.AnalyticsView)]
    [SwaggerOperation(Summary = "Filled shifts by the escalation step they were filled after")]
    public async Task<ActionResult<EscalationFillReportModel>> GetEscalationFill([FromQuery, Required] AnalyticsFilterModel filter)
        => Ok(await _mediator.Send(new GetEscalationFillAnalyticsQuery(filter)));

    [HttpGet(ForecastPath)]
    [HasPermission(PermissionConstants.AnalyticsView)]
    [SwaggerOperation(Summary = "Expected shift demand for the next four weeks against what the clinician pool has recently filled, by discipline and shift type (agency staff)")]
    public async Task<ActionResult<AgencyForecastModel>> GetForecast()
        => Ok(await _mediator.Send(new GetAgencyForecastQuery()));

    [HttpGet(ClinicianPoolPath)]
    [HasPermission(PermissionConstants.AnalyticsView)]
    [SwaggerOperation(Summary = "Active, new and lapsed clinicians, utilisation and repeat rate, by discipline, as of the end date")]
    public async Task<ActionResult<ClinicianPoolReportModel>> GetClinicianPool([FromQuery, Required] AnalyticsFilterModel filter)
        => Ok(await _mediator.Send(new GetClinicianPoolAnalyticsQuery(filter)));
}
