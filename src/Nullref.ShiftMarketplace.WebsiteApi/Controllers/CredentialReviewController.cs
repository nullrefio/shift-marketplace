using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialDocument.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Staff review of uploaded credentials")]
public class CredentialReviewController : AppControllerBase
{
    public CredentialReviewController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "credential-review";

    [HttpGet("")]
    [HasPermission(PermissionConstants.ClinicianManage)]
    [SwaggerOperation(Summary = "Uploaded credentials waiting for review, oldest first, or those with another status")]
    public async Task<ActionResult<List<CredentialDocumentModel>>> GetCredentialReviews([FromQuery] CredentialReviewFilterModel filter)
        => Ok(await _mediator.Send(new ReviewCredentialDocumentQuery(filter)));

    [HttpPost("{documentId:guid}/approve")]
    [HasPermission(PermissionConstants.ClinicianManage)]
    [SwaggerOperation(Summary = "Approve a document. Its credential counts toward eligibility, with the expiry date the reviewer confirms")]
    public async Task<ActionResult<CredentialDocumentModel>> ExecuteCredentialReviewApprove([FromRoute, Required] Guid documentId, [FromBody, Required] SaveCredentialApprovalModel model)
        => Ok(await _mediator.Send(new ApproveCredentialDocumentCommand(documentId, model)));

    [HttpPost("{documentId:guid}/reject")]
    [HasPermission(PermissionConstants.ClinicianManage)]
    [SwaggerOperation(Summary = "Turn a document down, with a reason the clinician is sent")]
    public async Task<ActionResult<CredentialDocumentModel>> ExecuteCredentialReviewReject([FromRoute, Required] Guid documentId, [FromBody, Required] SaveCredentialRejectionModel model)
        => Ok(await _mediator.Send(new RejectCredentialDocumentCommand(documentId, model)));
}
