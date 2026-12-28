using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Recommendation.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Recommendation.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/facility/{{facilityId:guid}}/{ControllerMainPath}")]
[SwaggerTag("What to offer on a shift about to be posted")]
public class RecommendationController : AppControllerBase
{
    public RecommendationController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "recommendation";

    [HttpGet("incentive")]
    [HasPermission(PermissionConstants.ShiftPost)]
    [SwaggerOperation(Summary = "The incentive that has filled similar shifts, with the shifts it is based on. Never changes the base rate")]
    public async Task<ActionResult<RecommendationModel>> GetIncentiveRecommendation([FromRoute, Required] Guid facilityId, [FromQuery, Required] RecommendationFilterModel filter)
        => Ok(await _mediator.Send(new IncentiveRecommendationQuery(facilityId, filter)));
}
