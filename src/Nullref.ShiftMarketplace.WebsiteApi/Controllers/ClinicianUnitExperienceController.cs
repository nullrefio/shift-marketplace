using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.UnitExperience.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.UnitExperience.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.UnitExperience.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/clinician/{{clinicianId:guid}}/{ControllerMainPath}")]
[SwaggerTag("Years a clinician has worked in each unit type")]
public class ClinicianUnitExperienceController : AppControllerBase
{
    public ClinicianUnitExperienceController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "unit-experience";

    [HttpGet]
    [HasPermission(PermissionConstants.ClinicianView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "List unit experience")]
    public async Task<ActionResult<List<UnitExperienceModel>>> GetUnitExperience([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new ListUnitExperienceQuery(clinicianId)));

    [HttpPut]
    [HasPermission(PermissionConstants.ClinicianManage, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Set the years worked in a unit type")]
    public async Task<ActionResult<List<UnitExperienceModel>>> UpdateUnitExperience([FromRoute, Required] Guid clinicianId, [FromBody, Required] SaveUnitExperienceModel model)
        => Ok(await _mediator.Send(new UpsertUnitExperienceCommand(clinicianId, model)));

    [HttpDelete("{unitType}")]
    [HasPermission(PermissionConstants.ClinicianManage, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Remove a unit type")]
    public async Task<ActionResult> DeleteUnitExperience([FromRoute, Required] Guid clinicianId, [FromRoute, Required] UnitTypeConstants unitType)
    {
        await _mediator.Send(new DeleteUnitExperienceCommand(clinicianId, unitType));
        return NoContent();
    }
}
