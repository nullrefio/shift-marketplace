using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Posting and managing shifts")]
public class ShiftController : AppControllerBase
{
    public ShiftController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "shift";

    [HttpGet]
    [HasPermission(PermissionConstants.ShiftView)]
    [SwaggerOperation(Summary = "List shifts (a facility user sees only their facility's)")]
    public async Task<ActionResult<PaginatedResponseModel<ShiftModel, ShiftFilterModel>>> GetShifts([FromQuery, Required] ShiftFilterModel filter)
        => Ok(await _mediator.Send(new ListShiftQuery(filter)));

    [HttpGet("{shiftId:guid}")]
    [HasPermission(PermissionConstants.ShiftView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Get a shift (a clinician sees it only if eligible or booked)")]
    public async Task<ActionResult<ShiftModel>> GetShift([FromRoute, Required] Guid shiftId)
        => Ok(await _mediator.Send(new FindShiftQuery(shiftId)));

    [HttpPost]
    [HasPermission(PermissionConstants.ShiftPost)]
    [SwaggerOperation(Summary = "Post one shift")]
    public async Task<ActionResult<ShiftModel>> CreateShift([FromBody, Required] SaveShiftModel model)
        => CreatedModel(await _mediator.Send(new CreateShiftCommand(model)));

    [HttpPost("bulk")]
    [HasPermission(PermissionConstants.ShiftPost)]
    [SwaggerOperation(Summary = "Post a week of shifts at once")]
    public async Task<ActionResult<List<ShiftModel>>> CreateShiftBulk([FromBody, Required] BulkCreateShiftModel model)
        => CreatedModel(await _mediator.Send(new BulkCreateShiftCommand(model)));

    [HttpPut("{shiftId:guid}")]
    [HasPermission(PermissionConstants.ShiftPost)]
    [SwaggerOperation(Summary = "Edit a draft or open shift with no requests")]
    public async Task<ActionResult<ShiftModel>> UpdateShift([FromRoute, Required] Guid shiftId, [FromBody, Required] SaveShiftModel model)
        => Ok(await _mediator.Send(new UpdateShiftCommand(shiftId, model)));

    [HttpPut("{shiftId:guid}/incentive")]
    [HasPermission(PermissionConstants.ShiftPost)]
    [SwaggerOperation(Summary = "Add a visible incentive to a hard-to-fill shift")]
    public async Task<ActionResult<ShiftModel>> UpdateShiftIncentive([FromRoute, Required] Guid shiftId, [FromBody, Required] AddIncentiveModel model)
        => Ok(await _mediator.Send(new AddIncentiveShiftCommand(shiftId, model)));

    [HttpPost("{shiftId:guid}/post")]
    [HasPermission(PermissionConstants.ShiftPost)]
    [SwaggerOperation(Summary = "Open a draft shift for clinicians")]
    public async Task<ActionResult<ShiftModel>> ExecutePostShift([FromRoute, Required] Guid shiftId)
        => Ok(await _mediator.Send(new PostShiftCommand(shiftId)));

    [HttpPost("{shiftId:guid}/cancel")]
    [HasPermission(PermissionConstants.ShiftPost)]
    [SwaggerOperation(Summary = "Cancel a shift (a filled shift applies the facility cancellation window and fee)")]
    public async Task<ActionResult<ShiftModel>> ExecuteCancelShift([FromRoute, Required] Guid shiftId, [FromBody, Required] CancelShiftModel model)
        => Ok(await _mediator.Send(new CancelShiftCommand(shiftId, model)));
}
