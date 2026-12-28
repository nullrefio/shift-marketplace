using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/facility/{{facilityId:guid}}/{ControllerMainPath}")]
[SwaggerTag("Every worked shift with the credentials that were valid on the shift date")]
public class ComplianceController : AppControllerBase
{
    public ComplianceController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "compliance";
    internal const string ExportPath = "export";

    [HttpGet]
    [HasPermission(PermissionConstants.ComplianceExport)]
    [SwaggerOperation(Summary = "Worked shifts in a date range with the clinician, credentials valid on the shift date, approver and check-in and out")]
    public async Task<ActionResult<List<ComplianceRowModel>>> GetFacilityCompliance([FromRoute, Required] Guid facilityId, [FromQuery, Required] ComplianceExportFilterModel range)
        => Ok(await _mediator.Send(new ListComplianceQuery(facilityId, range)));

    [HttpGet(ExportPath)]
    [HasPermission(PermissionConstants.ComplianceExport)]
    [SwaggerOperation(Summary = "The same rows as a CSV file")]
    public async Task<IActionResult> GetFileCompliance([FromRoute, Required] Guid facilityId, [FromQuery, Required] ComplianceExportFilterModel range)
    {
        var file = await _mediator.Send(new ExportComplianceQuery(facilityId, range));
        return File(file.Content, "text/csv", file.FileName);
    }
}
