using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("The append-only record of who changed what")]
public class AuditController : AppControllerBase
{
    public AuditController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "audit";
    internal const string ExportPath = "export";

    [HttpGet]
    [HasPermission(PermissionConstants.AuditView)]
    [SwaggerOperation(Summary = "The audit log, newest first, with filters")]
    public async Task<ActionResult<PaginatedResponseModel<AuditEventModel, AuditFilterModel>>> GetEvents([FromQuery, Required] AuditFilterModel filter)
        => Ok(await _mediator.Send(new ListAuditQuery(filter)));

    [HttpGet(ExportPath)]
    [HasPermission(PermissionConstants.AuditView)]
    [SwaggerOperation(Summary = "The audit log as a CSV file, with the same filters")]
    public async Task<IActionResult> GetFileEvents([FromQuery, Required] AuditFilterModel filter)
    {
        var file = await _mediator.Send(new ExportAuditQuery(filter));
        return File(file.Content, "text/csv", file.FileName);
    }
}
