using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Message.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Message.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Message.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("The wording of each notification, per kind and channel")]
public class MessageTemplateController : AppControllerBase
{
    public MessageTemplateController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "message-template";

    [HttpGet]
    [HasPermission(PermissionConstants.MessageTemplateManage)]
    [SwaggerOperation(Summary = "Every kind and channel with the wording in use, the built-in wording and the merge fields")]
    public async Task<ActionResult<List<MessageTemplateModel>>> GetMessageTemplates()
        => Ok(await _mediator.Send(new ListMessageQuery()));

    [HttpPut("{kind}/{channel}")]
    [HasPermission(PermissionConstants.MessageTemplateManage)]
    [SwaggerOperation(Summary = "Replace the built-in wording for one kind on one channel")]
    public async Task<ActionResult<MessageTemplateModel>> UpdateMessageTemplate([FromRoute, Required] NotificationKindConstants kind, [FromRoute, Required] NotificationChannelConstants channel, [FromBody, Required] SaveMessageTemplateModel model)
        => Ok(await _mediator.Send(new SaveMessageCommand(kind, channel, model)));

    [HttpDelete("{kind}/{channel}")]
    [HasPermission(PermissionConstants.MessageTemplateManage)]
    [SwaggerOperation(Summary = "Go back to the built-in wording")]
    public async Task<ActionResult> DeleteMessageTemplate([FromRoute, Required] NotificationKindConstants kind, [FromRoute, Required] NotificationChannelConstants channel)
    {
        await _mediator.Send(new ResetMessageCommand(kind, channel));
        return NoContent();
    }

    [HttpPost("{kind}/{channel}/preview")]
    [HasPermission(PermissionConstants.MessageTemplateManage)]
    [SwaggerOperation(Summary = "Render the wording with sample values, without saving it")]
    public async Task<ActionResult<MessagePreviewModel>> ExecuteMessageTemplatePreview([FromRoute, Required] NotificationKindConstants kind, [FromRoute, Required] NotificationChannelConstants channel, [FromBody, Required] SaveMessageTemplateModel model)
        => Ok(await _mediator.Send(new PreviewMessageCommand(kind, channel, model)));
}
