using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Rating.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Rating.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Rating.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/booking/{{bookingId:guid}}/{ControllerMainPath}")]
[SwaggerTag("Ratings after a completed shift")]
public class RatingController : AppControllerBase
{
    public RatingController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "rating";

    [HttpGet]
    [HasPermission(PermissionConstants.RatingSubmit)]
    [SwaggerOperation(Summary = "List the ratings on a booking you may see")]
    public async Task<ActionResult<List<RatingModel>>> GetRatings([FromRoute, Required] Guid bookingId)
        => Ok(await _mediator.Send(new ListRatingQuery(bookingId)));

    [HttpPost]
    [HasPermission(PermissionConstants.RatingSubmit)]
    [SwaggerOperation(Summary = "Rate the other party (clinician rates the facility; a facility user rates the clinician)")]
    public async Task<ActionResult<RatingModel>> CreateRating([FromRoute, Required] Guid bookingId, [FromBody, Required] SaveRatingModel model)
        => CreatedModel(await _mediator.Send(new CreateRatingCommand(bookingId, model)));
}
