using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Value.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/facility/{{facilityId:guid}}/{ControllerMainPath}")]
[SwaggerTag("Savings against the facility's own baseline, spend against its budget, and the check made before posting")]
public class ValueController : AppControllerBase
{
    public ValueController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "value";
    internal const string BudgetCheckPath = "budget-check";
    internal const string BaselinePath = "baseline";
    internal const string BudgetPath = "budget";

    [HttpGet]
    [HasPermission(PermissionConstants.ValueView)]
    [SwaggerOperation(Summary = "The facility's value page: savings, spend against budget with a projected month-end, fill rate, time to fill, favourites and reliability")]
    public async Task<ActionResult<FacilityValueModel>> GetFacilityValue([FromRoute, Required] Guid facilityId)
        => Ok(await _mediator.Send(new GetFacilityValueQuery(facilityId)));

    [HttpGet(BudgetCheckPath)]
    [HasPermission(PermissionConstants.ShiftPost)]
    [SwaggerOperation(Summary = "Would posting these shifts push the unit over its monthly budget? A warning only; posting is never blocked")]
    public async Task<ActionResult<BudgetWarningModel>> GetBudgetCheck([FromRoute, Required] Guid facilityId, [FromQuery, Required] BudgetCheckFilterModel check)
        => Ok(await _mediator.Send(new GetBudgetCheckValueQuery(facilityId, check)));

    [HttpGet(BaselinePath)]
    [HasPermission(PermissionConstants.ValueView)]
    [SwaggerOperation(Summary = "List the facility's savings baselines")]
    public async Task<ActionResult<List<BaselineModel>>> GetBaselines([FromRoute, Required] Guid facilityId)
        => Ok(await _mediator.Send(new ListBaselinesValueQuery(facilityId)));

    [HttpPut(BaselinePath)]
    [HasPermission(PermissionConstants.BaselineManage)]
    [SwaggerOperation(Summary = "Set a baseline for a discipline from a date; the same discipline and date is replaced")]
    public async Task<ActionResult<BaselineModel>> UpdateBaseline([FromRoute, Required] Guid facilityId, [FromBody, Required] SaveBaselineModel model)
        => Ok(await _mediator.Send(new SaveBaselineValueCommand(facilityId, model)));

    [HttpDelete(BaselinePath + "/{baselineId:guid}")]
    [HasPermission(PermissionConstants.BaselineManage)]
    [SwaggerOperation(Summary = "Remove a baseline")]
    public async Task<IActionResult> DeleteBaseline([FromRoute, Required] Guid facilityId, [FromRoute, Required] Guid baselineId)
    {
        await _mediator.Send(new DeleteBaselineValueCommand(facilityId, baselineId));
        return NoContent();
    }

    [HttpGet(BudgetPath)]
    [HasPermission(PermissionConstants.ValueView)]
    [SwaggerOperation(Summary = "List the facility's monthly budgets for a year")]
    public async Task<ActionResult<List<BudgetModel>>> GetBudgets([FromRoute, Required] Guid facilityId, [FromQuery, Required] int year)
        => Ok(await _mediator.Send(new ListBudgetsValueQuery(facilityId, year)));

    [HttpPut(BudgetPath)]
    [HasPermission(PermissionConstants.BudgetManage)]
    [SwaggerOperation(Summary = "Set a month's budget for a unit or the whole facility")]
    public async Task<ActionResult<BudgetModel>> UpdateBudget([FromRoute, Required] Guid facilityId, [FromBody, Required] SaveBudgetModel model)
        => Ok(await _mediator.Send(new SaveBudgetValueCommand(facilityId, model)));

    [HttpDelete(BudgetPath + "/{budgetId:guid}")]
    [HasPermission(PermissionConstants.BudgetManage)]
    [SwaggerOperation(Summary = "Remove a monthly budget")]
    public async Task<IActionResult> DeleteBudget([FromRoute, Required] Guid facilityId, [FromRoute, Required] Guid budgetId)
    {
        await _mediator.Send(new DeleteBudgetValueCommand(facilityId, budgetId));
        return NoContent();
    }
}
