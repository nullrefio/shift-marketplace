using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("A clinician's schedule, cancellations and check-in")]
public class BookingController : AppControllerBase
{
    public BookingController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "booking";

    [HttpGet("mine")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "List the signed-in clinician's bookings")]
    public async Task<ActionResult<PaginatedResponseModel<BookingModel, BookingFilterModel>>> GetMyBookings([FromQuery, Required] BookingFilterModel paging)
        => Ok(await _mediator.Send(new ListMineBookingQuery(paging)));

    [HttpPost("{bookingId:guid}/cancel")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Cancel your booking (inside the facility's window it records a reliability event)")]
    public async Task<ActionResult<BookingModel>> ExecuteCancel([FromRoute, Required] Guid bookingId, [FromBody, Required] CancelBookingModel model)
        => Ok(await _mediator.Send(new CancelOwnBookingCommand(bookingId, model)));

    [HttpPost("{bookingId:guid}/check-in")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Check in. The clinician's location is optional; outside the facility's radius the caller has to confirm (acceptOutside)")]
    public async Task<ActionResult<BookingModel>> ExecuteCheckIn([FromRoute, Required] Guid bookingId, [FromBody] SaveCheckPointModel? model = null)
        => Ok(await _mediator.Send(new CheckInBookingCommand(bookingId, model ?? new SaveCheckPointModel())));

    [HttpPost("{bookingId:guid}/check-out")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Check out; the hours then wait for the facility to sign them off before they go to Timesheets")]
    public async Task<ActionResult<BookingModel>> ExecuteCheckOut([FromRoute, Required] Guid bookingId, [FromBody] SaveCheckPointModel? model = null)
        => Ok(await _mediator.Send(new CheckOutBookingCommand(bookingId, model ?? new SaveCheckPointModel())));
}
