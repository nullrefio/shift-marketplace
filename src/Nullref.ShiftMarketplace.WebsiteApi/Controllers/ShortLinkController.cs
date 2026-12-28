using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShortLink.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShortLink.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("The short link in a text message")]
public class ShortLinkController : AppControllerBase
{
    public ShortLinkController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "short-link";

    [HttpGet("{code}")]
    [HasPermission(PermissionConstants.ShiftClaim, PermissionConstants.ShiftView)]
    [SwaggerOperation(Summary = "Which shift a short link opens")]
    public async Task<ActionResult<ShortLinkTargetModel>> GetShortLink([FromRoute, Required] string code)
        => Ok(await _mediator.Send(new ResolveShortLinkQuery(code)));
}
