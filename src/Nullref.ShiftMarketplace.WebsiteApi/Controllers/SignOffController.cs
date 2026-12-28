using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SignOff.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Confirming the hours of worked shifts")]
public class SignOffController : AppControllerBase
{
    public SignOffController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "sign-off";

    [HttpGet("")]
    [HasPermission(PermissionConstants.ShiftView)]
    [SwaggerOperation(Summary = "Worked shifts of the caller's facilities: waiting for their hours to be confirmed, or (signed=true) confirmed in the last 30 days")]
    public async Task<ActionResult<List<SignOffItemModel>>> GetSignOffs([FromQuery] bool signed = false)
        => Ok(await _mediator.Send(new ListSignOffQuery(signed)));

    [HttpPost("{bookingId:guid}")]
    [HasPermission(PermissionConstants.ShiftPost)]
    [SwaggerOperation(Summary = "Confirm a shift's hours as scheduled, or with different start and end times and a note. Releases them to Timesheets")]
    public async Task<ActionResult<SignOffItemModel>> ExecuteSignOff([FromRoute, Required] Guid bookingId, [FromBody, Required] SaveSignOffModel model)
        => Ok(await _mediator.Send(new ApproveSignOffCommand(bookingId, model)));
}
