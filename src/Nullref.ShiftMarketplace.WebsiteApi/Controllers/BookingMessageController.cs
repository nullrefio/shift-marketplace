using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftMessage.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftMessage.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShiftMessage.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/booking/{{bookingId:guid}}/{ControllerMainPath}")]
[SwaggerTag("The thread about a booking, between the clinician, the facility and the agency")]
public class BookingMessageController : AppControllerBase
{
    public BookingMessageController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "message";

    [HttpGet("")]
    [HasPermission(PermissionConstants.ShiftView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "The messages about a booking, oldest first. Only the booked clinician, the facility's users and agency staff can read them")]
    public async Task<ActionResult<List<ShiftMessageModel>>> GetShiftMessages([FromRoute, Required] Guid bookingId)
        => Ok(await _mediator.Send(new ListShiftMessageQuery(bookingId)));

    [HttpPost("")]
    [HasPermission(PermissionConstants.ShiftPost, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Write a message in the booking's thread. The other side is notified")]
    public async Task<ActionResult<ShiftMessageModel>> CreateShiftMessage([FromRoute, Required] Guid bookingId, [FromBody, Required] CreateShiftMessageModel model)
        => CreatedModel(await _mediator.Send(new SendShiftMessageCommand(bookingId, model)));
}
