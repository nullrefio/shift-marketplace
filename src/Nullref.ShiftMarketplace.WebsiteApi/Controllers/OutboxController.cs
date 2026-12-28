using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Outbox.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Outbox.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Messages exactly as the recipient got them")]
public class OutboxController : AppControllerBase
{
    public OutboxController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "outbox";

    [HttpGet("{outboxMessageId:guid}")]
    [HasPermission(PermissionConstants.NotificationLogView)]
    [SwaggerOperation(Summary = "One message in full (the notification log's View message)")]
    public async Task<ActionResult<OutboxMessageModel>> GetOutboxMessage([FromRoute, Required] Guid outboxMessageId)
        => Ok(await _mediator.Send(new GetOutboxQuery(outboxMessageId)));
}
