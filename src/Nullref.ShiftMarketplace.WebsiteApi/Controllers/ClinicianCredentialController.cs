using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Credential.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Credential.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Credential.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/clinician/{{clinicianId:guid}}/{ControllerMainPath}")]
[SwaggerTag("Credential Vault stand-in rows")]
public class ClinicianCredentialController : AppControllerBase
{
    public ClinicianCredentialController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "credential";

    [HttpGet]
    [HasPermission(PermissionConstants.ClinicianView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "List a clinician's credentials")]
    public async Task<ActionResult<List<CredentialModel>>> GetCredentials([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new ListCredentialQuery(clinicianId)));

    [HttpPost]
    [HasPermission(PermissionConstants.ClinicianManage)]
    [SwaggerOperation(Summary = "Add a credential (stand-in for Credential Vault)")]
    public async Task<ActionResult<CredentialModel>> CreateCredential([FromRoute, Required] Guid clinicianId, [FromBody, Required] SaveCredentialModel model)
        => CreatedModel(await _mediator.Send(new CreateCredentialCommand(clinicianId, model)));

    [HttpPut("{credentialId:guid}")]
    [HasPermission(PermissionConstants.ClinicianManage)]
    [SwaggerOperation(Summary = "Update a credential")]
    public async Task<ActionResult<CredentialModel>> UpdateCredential([FromRoute, Required] Guid clinicianId, [FromRoute, Required] Guid credentialId, [FromBody, Required] SaveCredentialModel model)
        => Ok(await _mediator.Send(new UpdateCredentialCommand(clinicianId, credentialId, model)));

    [HttpDelete("{credentialId:guid}")]
    [HasPermission(PermissionConstants.ClinicianManage)]
    [SwaggerOperation(Summary = "Remove a credential")]
    public async Task<ActionResult> DeleteCredential([FromRoute, Required] Guid clinicianId, [FromRoute, Required] Guid credentialId)
    {
        await _mediator.Send(new DeleteCredentialCommand(clinicianId, credentialId));
        return NoContent();
    }
}
