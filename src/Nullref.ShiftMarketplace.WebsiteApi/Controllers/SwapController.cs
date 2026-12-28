using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Giving a booked shift to a colleague")]
public class SwapController : AppControllerBase
{
    public SwapController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "swap";

    [HttpGet("")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Shifts colleagues are offering that the clinician could take, and the clinician's own swaps")]
    public async Task<ActionResult<SwapBoardModel>> GetSwaps()
        => Ok(await _mediator.Send(new GetSwapQuery()));

    [HttpGet("approvals")]
    [HasPermission(PermissionConstants.RequestReview)]
    [SwaggerOperation(Summary = "Swaps waiting for the facility to approve")]
    public async Task<ActionResult<List<SwapModel>>> GetSwapApprovals()
        => Ok(await _mediator.Send(new ApprovalsSwapQuery()));

    [HttpPost("booking/{bookingId:guid}")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Offer a booked shift to eligible colleagues; the clinician stays booked until someone takes it")]
    public async Task<ActionResult<SwapModel>> CreateSwap([FromRoute, Required] Guid bookingId, [FromBody, Required] OpenSwapModel model)
        => CreatedModel(await _mediator.Send(new OfferSwapCommand(bookingId, model)));

    [HttpPost("{swapId:guid}/take")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Take over an offered shift: it is the clinician's at once, or once the facility approves")]
    public async Task<ActionResult<SwapModel>> ExecuteSwapTake([FromRoute, Required] Guid swapId)
        => Ok(await _mediator.Send(new TakeSwapCommand(swapId)));

    [HttpDelete("{swapId:guid}")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Take an offer back; the clinician keeps the shift")]
    public async Task<ActionResult<SwapModel>> DeleteSwap([FromRoute, Required] Guid swapId)
        => Ok(await _mediator.Send(new WithdrawSwapCommand(swapId)));

    [HttpPost("{swapId:guid}/approve")]
    [HasPermission(PermissionConstants.RequestReview)]
    [SwaggerOperation(Summary = "Approve a swap: the shift moves to the clinician who took it")]
    public async Task<ActionResult<SwapModel>> ExecuteSwapApprove([FromRoute, Required] Guid swapId)
        => Ok(await _mediator.Send(new ApproveSwapCommand(swapId)));

    [HttpPost("{swapId:guid}/decline")]
    [HasPermission(PermissionConstants.RequestReview)]
    [SwaggerOperation(Summary = "Turn a swap down; the original clinician keeps the shift and the offer is open again")]
    public async Task<ActionResult<SwapModel>> ExecuteSwapDecline([FromRoute, Required] Guid swapId)
        => Ok(await _mediator.Send(new DeclineSwapCommand(swapId)));
}
