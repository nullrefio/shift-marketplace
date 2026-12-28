using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route("api/v{version:apiVersion}/shift/{shiftId:guid}")]
[SwaggerTag("Claiming and requesting a shift, and reviewing requests")]
public class ShiftBookingController : AppControllerBase
{
    public ShiftBookingController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "shift-booking";

    [HttpPost("claim")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Claim an instant-book shift")]
    public async Task<ActionResult<BookingModel>> ExecuteClaim([FromRoute, Required] Guid shiftId)
        => Ok(await _mediator.Send(new ClaimBookingCommand(shiftId)));

    [HttpPost("request")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Ask for a request-mode shift")]
    public async Task<ActionResult<ShiftRequestModel>> CreateRequest([FromRoute, Required] Guid shiftId, [FromBody, Required] RequestShiftModel model)
        => CreatedModel(await _mediator.Send(new RequestBookingCommand(shiftId, model)));

    [HttpDelete("request")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Withdraw your pending request")]
    public async Task<ActionResult> DeleteRequest([FromRoute, Required] Guid shiftId)
    {
        await _mediator.Send(new WithdrawBookingCommand(shiftId));
        return NoContent();
    }

    [HttpGet("request")]
    [HasPermission(PermissionConstants.RequestReview)]
    [SwaggerOperation(Summary = "List the requests on a shift, ranked")]
    public async Task<ActionResult<List<ShiftRequestModel>>> GetRequests([FromRoute, Required] Guid shiftId)
        => Ok(await _mediator.Send(new ListRequestsBookingQuery(shiftId)));

    [HttpPost("request/{requestId:guid}/accept")]
    [HasPermission(PermissionConstants.RequestReview)]
    [SwaggerOperation(Summary = "Accept a request: books the clinician and declines the rest")]
    public async Task<ActionResult<BookingModel>> ExecuteAcceptRequest([FromRoute, Required] Guid shiftId, [FromRoute, Required] Guid requestId)
        => Ok(await _mediator.Send(new AcceptBookingCommand(shiftId, requestId)));

    [HttpPut("request/{requestId:guid}/decline")]
    [HasPermission(PermissionConstants.RequestReview)]
    [SwaggerOperation(Summary = "Decline a request")]
    public async Task<ActionResult> UpdateRequestDeclineNoReturn([FromRoute, Required] Guid shiftId, [FromRoute, Required] Guid requestId)
    {
        await _mediator.Send(new DeclineBookingCommand(shiftId, requestId));
        return NoContent();
    }
}
