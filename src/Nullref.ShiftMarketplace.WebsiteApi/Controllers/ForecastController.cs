using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Forecast.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Forecast.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/facility/{{facilityId:guid}}/{ControllerMainPath}")]
[SwaggerTag("What a facility can expect to need over the next four weeks")]
public class ForecastController : AppControllerBase
{
    public ForecastController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "forecast";

    [HttpGet("")]
    [HasPermission(PermissionConstants.ShiftPost)]
    [SwaggerOperation(Summary = "Expected shifts for the next four weeks by unit type, day and shift type, with a likely range")]
    public async Task<ActionResult<FacilityForecastModel>> GetForecast([FromRoute, Required] Guid facilityId)
        => Ok(await _mediator.Send(new GetFacilityForecastQuery(facilityId)));
}
