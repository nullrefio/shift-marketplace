using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FavoriteFacility.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FavoriteFacility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FavoriteFacility.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/clinician/{{clinicianId:guid}}/{ControllerMainPath}")]
[SwaggerTag("The facilities a clinician has starred")]
public class ClinicianFavoriteFacilityController : AppControllerBase
{
    public ClinicianFavoriteFacilityController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "favorite-facility";

    [HttpGet("")]
    [HasPermission(PermissionConstants.ClinicianView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Every facility the clinician can work at, starred ones first")]
    public async Task<ActionResult<List<FavoriteFacilityModel>>> GetFavoriteFacilities([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new ListFavoriteFacilityQuery(clinicianId)));

    [HttpPost("")]
    [HasPermission(PermissionConstants.ClinicianManage, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Star a facility: its shifts rank higher and are offered sooner")]
    public async Task<ActionResult<List<FavoriteFacilityModel>>> CreateFavoriteFacility([FromRoute, Required] Guid clinicianId, [FromBody, Required] AddFavoriteFacilityModel model)
        => CreatedModel(await _mediator.Send(new AddFavoriteFacilityCommand(clinicianId, model)));

    [HttpDelete("{facilityId:guid}")]
    [HasPermission(PermissionConstants.ClinicianManage, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Remove a facility from the starred list")]
    public async Task<ActionResult<List<FavoriteFacilityModel>>> DeleteFavoriteFacility([FromRoute, Required] Guid clinicianId, [FromRoute, Required] Guid facilityId)
        => Ok(await _mediator.Send(new RemoveFavoriteFacilityCommand(clinicianId, facilityId)));
}
