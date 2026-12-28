using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/clinician/{{clinicianId:guid}}/{ControllerMainPath}")]
[SwaggerTag("A clinician's uploaded credential files")]
public class ClinicianCredentialDocumentController : AppControllerBase
{
    public ClinicianCredentialDocumentController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "credential-document";

    [HttpGet("")]
    [HasPermission(PermissionConstants.ClinicianView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "The files uploaded for this clinician and where each review stands")]
    public async Task<ActionResult<List<CredentialDocumentModel>>> GetCredentialDocuments([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new ListCredentialDocumentQuery(clinicianId)));

    [HttpGet("{documentId:guid}/file")]
    [HasPermission(PermissionConstants.ClinicianView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Download an uploaded file. Opening one is written to the audit log")]
    public async Task<IActionResult> GetFileCredentialDocument([FromRoute, Required] Guid clinicianId, [FromRoute, Required] Guid documentId)
    {
        var file = await _mediator.Send(new FileCredentialDocumentQuery(clinicianId, documentId));
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("")]
    [HasPermission(PermissionConstants.ClinicianManage, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Upload a PDF, PNG or JPEG (up to 5 MB) of a license or certification for review")]
    public async Task<ActionResult<CredentialDocumentModel>> CreateCredentialDocument([FromRoute, Required] Guid clinicianId, [FromBody, Required] CreateCredentialDocumentModel model)
        => CreatedModel(await _mediator.Send(new UploadCredentialDocumentCommand(clinicianId, model)));
}
