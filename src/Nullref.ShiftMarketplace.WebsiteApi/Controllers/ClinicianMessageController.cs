using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Outbox.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Outbox.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/clinician/{{clinicianId:guid}}/{ControllerMainPath}")]
[SwaggerTag("What a clinician was sent")]
public class ClinicianMessageController : AppControllerBase
{
    public ClinicianMessageController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "message";

    [HttpGet]
    [HasPermission(PermissionConstants.ClinicianView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "The clinician's messages, newest first")]
    public async Task<ActionResult<PaginatedResponseModel<OutboxSummaryModel, OutboxFilterModel>>> GetClinicianMessages([FromRoute, Required] Guid clinicianId, [FromQuery, Required] OutboxFilterModel filter)
        => Ok(await _mediator.Send(new ListForClinicianOutboxQuery(clinicianId, filter)));

    [HttpGet("{outboxMessageId:guid}")]
    [HasPermission(PermissionConstants.ClinicianView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "One message in full")]
    public async Task<ActionResult<OutboxMessageModel>> GetClinicianMessage([FromRoute, Required] Guid clinicianId, [FromRoute, Required] Guid outboxMessageId)
        => Ok(await _mediator.Send(new GetForClinicianOutboxQuery(clinicianId, outboxMessageId)));
}
