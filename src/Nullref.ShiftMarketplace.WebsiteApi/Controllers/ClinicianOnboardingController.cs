using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Onboarding.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Onboarding.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Onboarding.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/clinician/{{clinicianId:guid}}/{ControllerMainPath}")]
[SwaggerTag("A clinician's first sign-in setup")]
public class ClinicianOnboardingController : AppControllerBase
{
    public ClinicianOnboardingController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "onboarding";

    [HttpGet("")]
    [HasPermission(PermissionConstants.ClinicianView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Which setup steps are done and whether the clinician can finish")]
    public async Task<ActionResult<OnboardingModel>> GetOnboarding([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new GetOnboardingQuery(clinicianId)));

    [HttpPut("profile")]
    [HasPermission(PermissionConstants.ClinicianManage, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Save the clinician's phone, home postal code and state, discipline and travel radius")]
    public async Task<ActionResult<OnboardingModel>> UpdateOnboardingProfile([FromRoute, Required] Guid clinicianId, [FromBody, Required] SaveOnboardingProfileModel model)
        => Ok(await _mediator.Send(new SaveProfileOnboardingCommand(clinicianId, model)));

    [HttpPost("complete")]
    [HasPermission(PermissionConstants.ClinicianManage, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Finish setup once the required steps are done")]
    public async Task<ActionResult<OnboardingModel>> ExecuteOnboardingComplete([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new CompleteOnboardingCommand(clinicianId)));
}
