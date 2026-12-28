using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Facility.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Facilities and their units")]
public class FacilityController : AppControllerBase
{
    public FacilityController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "facility";

    [HttpGet]
    [HasPermission(PermissionConstants.FacilityView)]
    [SwaggerOperation(Summary = "List the facilities the caller may see")]
    public async Task<ActionResult<List<FacilityModel>>> GetFacilities()
        => Ok(await _mediator.Send(new ListFacilityQuery()));

    [HttpGet("{facilityId:guid}")]
    [HasPermission(PermissionConstants.FacilityView)]
    [SwaggerOperation(Summary = "Get a facility")]
    public async Task<ActionResult<FacilityModel>> GetFacility([FromRoute, Required] Guid facilityId)
        => Ok(await _mediator.Send(new FindFacilityQuery(facilityId)));

    [HttpPost]
    [HasPermission(PermissionConstants.FacilityManage)]
    [SwaggerOperation(Summary = "Create a facility")]
    public async Task<ActionResult<FacilityModel>> CreateFacility([FromBody, Required] SaveFacilityModel model)
        => CreatedModel(await _mediator.Send(new CreateFacilityCommand(model)));

    [HttpPut("{facilityId:guid}")]
    [HasPermission(PermissionConstants.FacilityManage)]
    [SwaggerOperation(Summary = "Update a facility")]
    public async Task<ActionResult<FacilityModel>> UpdateFacility([FromRoute, Required] Guid facilityId, [FromBody, Required] SaveFacilityModel model)
        => Ok(await _mediator.Send(new UpdateFacilityCommand(facilityId, model)));

    [HttpGet("{facilityId:guid}/unit")]
    [HasPermission(PermissionConstants.FacilityView)]
    [SwaggerOperation(Summary = "List a facility's units")]
    public async Task<ActionResult<List<FacilityUnitModel>>> GetFacilityUnits([FromRoute, Required] Guid facilityId)
        => Ok(await _mediator.Send(new ListUnitsFacilityQuery(facilityId)));

    [HttpPost("{facilityId:guid}/unit")]
    [HasPermission(PermissionConstants.FacilityManage)]
    [SwaggerOperation(Summary = "Add a unit to a facility")]
    public async Task<ActionResult<FacilityUnitModel>> CreateFacilityUnit([FromRoute, Required] Guid facilityId, [FromBody, Required] SaveFacilityUnitModel model)
        => CreatedModel(await _mediator.Send(new AddUnitFacilityCommand(facilityId, model)));

    [HttpPut("{facilityId:guid}/unit/{facilityUnitId:guid}")]
    [HasPermission(PermissionConstants.FacilityManage)]
    [SwaggerOperation(Summary = "Update a unit")]
    public async Task<ActionResult<FacilityUnitModel>> UpdateFacilityUnit([FromRoute, Required] Guid facilityId, [FromRoute, Required] Guid facilityUnitId, [FromBody, Required] SaveFacilityUnitModel model)
        => Ok(await _mediator.Send(new UpdateUnitFacilityCommand(facilityId, facilityUnitId, model)));
}
