using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Escalation.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/facility/{{facilityId:guid}}/{ControllerMainPath}")]
[SwaggerTag("A facility's escalation plan")]
public class EscalationController : AppControllerBase
{
    public EscalationController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "escalation";

    [HttpGet("")]
    [HasPermission(PermissionConstants.EscalationManage)]
    [SwaggerOperation(Summary = "Get a facility's escalation plan (the suggested plan, switched off, if it never saved one)")]
    public async Task<ActionResult<EscalationPolicyModel>> GetEscalation([FromRoute, Required] Guid facilityId)
        => Ok(await _mediator.Send(new GetEscalationQuery(facilityId)));

    [HttpPut("")]
    [HasPermission(PermissionConstants.EscalationManage)]
    [SwaggerOperation(Summary = "Save a facility's escalation plan")]
    public async Task<ActionResult<EscalationPolicyModel>> UpdateEscalation([FromRoute, Required] Guid facilityId, [FromBody, Required] SaveEscalationPolicyModel model)
        => Ok(await _mediator.Send(new SaveEscalationCommand(facilityId, model)));
}

[Route("api/v{version:apiVersion}/shift/{shiftId:guid}/escalation")]
[SwaggerTag("A shift's escalation timeline")]
public class ShiftEscalationController : AppControllerBase
{
    public ShiftEscalationController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "shift-escalation";

    [HttpGet("")]
    [HasPermission(PermissionConstants.ShiftView)]
    [SwaggerOperation(Summary = "Get a shift's escalation timeline: what ran, what is planned, and where it was filled")]
    public async Task<ActionResult<ShiftEscalationModel>> GetShiftEscalation([FromRoute, Required] Guid shiftId)
        => Ok(await _mediator.Send(new TimelineEscalationQuery(shiftId)));
}
