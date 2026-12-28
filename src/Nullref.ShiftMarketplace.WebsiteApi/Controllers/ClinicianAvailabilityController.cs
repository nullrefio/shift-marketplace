using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Availability.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Availability.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Availability.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/clinician/{{clinicianId:guid}}/{ControllerMainPath}")]
[SwaggerTag("A clinician's weekly windows and blackouts")]
public class ClinicianAvailabilityController : AppControllerBase
{
    public ClinicianAvailabilityController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "availability";

    [HttpGet]
    [HasPermission(PermissionConstants.ClinicianView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "List availability")]
    public async Task<ActionResult<List<AvailabilityModel>>> GetAvailability([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new ListAvailabilityQuery(clinicianId)));

    [HttpPost]
    [HasPermission(PermissionConstants.ClinicianManage, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Add a weekly window or a blackout")]
    public async Task<ActionResult<AvailabilityModel>> CreateAvailability([FromRoute, Required] Guid clinicianId, [FromBody, Required] SaveAvailabilityModel model)
        => CreatedModel(await _mediator.Send(new CreateAvailabilityCommand(clinicianId, model)));

    [HttpDelete("{availabilityId:guid}")]
    [HasPermission(PermissionConstants.ClinicianManage, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Remove a window or blackout")]
    public async Task<ActionResult> DeleteAvailability([FromRoute, Required] Guid clinicianId, [FromRoute, Required] Guid availabilityId)
    {
        await _mediator.Send(new DeleteAvailabilityCommand(clinicianId, availabilityId));
        return NoContent();
    }
}
