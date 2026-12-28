using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FloatPool.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/facility/{{facilityId:guid}}/{ControllerMainPath}")]
[SwaggerTag("A facility's own float pool")]
public class FloatPoolController : AppControllerBase
{
    public FloatPoolController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "float-pool";

    [HttpGet("")]
    [HasPermission(PermissionConstants.FloatPoolManage)]
    [SwaggerOperation(Summary = "Get a facility's float pool: members, what they worked, the wait before the agency and the platform fee")]
    public async Task<ActionResult<FloatPoolModel>> GetFloatPool([FromRoute, Required] Guid facilityId)
        => Ok(await _mediator.Send(new GetFloatPoolQuery(facilityId)));

    [HttpPost("member")]
    [HasPermission(PermissionConstants.FloatPoolManage)]
    [SwaggerOperation(Summary = "Add a clinician to the pool by email; they are told by email")]
    public async Task<ActionResult<FloatPoolModel>> CreateFloatPoolMember([FromRoute, Required] Guid facilityId, [FromBody, Required] AddFloatPoolMemberModel model)
        => CreatedModel(await _mediator.Send(new AddFloatPoolCommand(facilityId, model)));

    [HttpDelete("member/{clinicianId:guid}")]
    [HasPermission(PermissionConstants.FloatPoolManage)]
    [SwaggerOperation(Summary = "Take a clinician out of the pool (shifts they are already booked on stay theirs)")]
    public async Task<ActionResult<FloatPoolModel>> DeleteFloatPoolMember([FromRoute, Required] Guid facilityId, [FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new RemoveFloatPoolCommand(facilityId, clinicianId)));

    [HttpPut("settings")]
    [HasPermission(PermissionConstants.FloatPoolManage)]
    [SwaggerOperation(Summary = "Set how long a new shift is offered to the pool before the agency")]
    public async Task<ActionResult<FloatPoolModel>> UpdateFloatPoolSettings([FromRoute, Required] Guid facilityId, [FromBody, Required] SaveFloatPoolSettingsModel model)
        => Ok(await _mediator.Send(new SaveSettingsFloatPoolCommand(facilityId, model)));
}
