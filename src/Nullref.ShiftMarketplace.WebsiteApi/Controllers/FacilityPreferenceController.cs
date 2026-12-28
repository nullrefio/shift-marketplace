using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FacilityPreference.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FacilityPreference.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.FacilityPreference.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route("api/v{version:apiVersion}/facility/{facilityId:guid}")]
[SwaggerTag("Favourite and blocked clinicians")]
public class FacilityPreferenceController : AppControllerBase
{
    public FacilityPreferenceController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "facility-preference";

    [HttpGet("favorite")]
    [HasPermission(PermissionConstants.FavoriteManage)]
    [SwaggerOperation(Summary = "List a facility's favourite clinicians")]
    public async Task<ActionResult<List<FacilityPreferenceModel>>> GetFavorites([FromRoute, Required] Guid facilityId)
        => Ok(await _mediator.Send(new ListFavoritesFacilityPreferenceQuery(facilityId)));

    [HttpPost("favorite")]
    [HasPermission(PermissionConstants.FavoriteManage)]
    [SwaggerOperation(Summary = "Add a favourite clinician")]
    public async Task<ActionResult<List<FacilityPreferenceModel>>> CreateFavorite([FromRoute, Required] Guid facilityId, [FromBody, Required] AddFacilityFavoriteModel model)
        => CreatedModel(await _mediator.Send(new AddFavoriteFacilityPreferenceCommand(facilityId, model)));

    [HttpDelete("favorite/{clinicianId:guid}")]
    [HasPermission(PermissionConstants.FavoriteManage)]
    [SwaggerOperation(Summary = "Remove a favourite clinician")]
    public async Task<ActionResult> DeleteFavorite([FromRoute, Required] Guid facilityId, [FromRoute, Required] Guid clinicianId)
    {
        await _mediator.Send(new RemoveFavoriteFacilityPreferenceCommand(facilityId, clinicianId));
        return NoContent();
    }

    [HttpGet("block")]
    [HasPermission(PermissionConstants.FavoriteManage)]
    [SwaggerOperation(Summary = "List a facility's do-not-send clinicians (the reason is for agency staff only)")]
    public async Task<ActionResult<List<FacilityPreferenceModel>>> GetBlocks([FromRoute, Required] Guid facilityId)
        => Ok(await _mediator.Send(new ListBlocksFacilityPreferenceQuery(facilityId)));

    [HttpPost("block")]
    [HasPermission(PermissionConstants.FavoriteManage)]
    [SwaggerOperation(Summary = "Block a clinician from a facility")]
    public async Task<ActionResult<List<FacilityPreferenceModel>>> CreateBlock([FromRoute, Required] Guid facilityId, [FromBody, Required] AddFacilityBlockModel model)
        => CreatedModel(await _mediator.Send(new AddBlockFacilityPreferenceCommand(facilityId, model)));

    [HttpDelete("block/{clinicianId:guid}")]
    [HasPermission(PermissionConstants.FavoriteManage)]
    [SwaggerOperation(Summary = "Unblock a clinician")]
    public async Task<ActionResult> DeleteBlock([FromRoute, Required] Guid facilityId, [FromRoute, Required] Guid clinicianId)
    {
        await _mediator.Send(new RemoveBlockFacilityPreferenceCommand(facilityId, clinicianId));
        return NoContent();
    }
}
