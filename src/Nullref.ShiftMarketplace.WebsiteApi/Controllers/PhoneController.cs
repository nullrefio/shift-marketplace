using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Phone.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Phone.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Phone.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("What a clinician's phone shows")]
public class PhoneController : AppControllerBase
{
    public PhoneController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "phone";

    // The gate here is wide on purpose: the service decides (PhonePreview, or the demo switch), so the demo can open it from any persona.
    [HttpGet]
    [HasPermission(PermissionConstants.PhonePreview, PermissionConstants.ShiftView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "The clinicians whose phones can be opened")]
    public async Task<ActionResult<List<PhoneClinicianModel>>> GetPhones()
        => Ok(await _mediator.Send(new ListPhoneQuery()));

    [HttpGet("{clinicianId:guid}")]
    [HasPermission(PermissionConstants.PhonePreview, PermissionConstants.ShiftView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "The clinician's texts, emails and pushes as their phone shows them")]
    public async Task<ActionResult<PhoneModel>> GetPhone([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new GetPhoneQuery(clinicianId)));

    [HttpPost("{clinicianId:guid}/reply")]
    [HasPermission(PermissionConstants.PhonePreview, PermissionConstants.ShiftView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Send a text as the clinician (their reply to what we texted them)")]
    public async Task<ActionResult<PhoneModel>> ExecutePhoneReply([FromRoute, Required] Guid clinicianId, [FromBody, Required] CreatePhoneReplyModel model)
        => Ok(await _mediator.Send(new ReplyPhoneCommand(clinicianId, model)));
}
