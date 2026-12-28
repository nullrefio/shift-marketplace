using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/clinician/{{clinicianId:guid}}/{ControllerMainPath}")]
[SwaggerTag("A clinician's pay, and instant pay")]
public class ClinicianEarningsController : AppControllerBase
{
    public ClinicianEarningsController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "earnings";

    [HttpGet("")]
    [HasPermission(PermissionConstants.ClinicianView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "This week, month and year to date, upcoming pay, each shift's pay and status, and what can be taken early")]
    public async Task<ActionResult<EarningsModel>> GetEarnings([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new GetEarningsQuery(clinicianId)));

    [HttpPost("advance")]
    [HasPermission(PermissionConstants.ClinicianManage, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Take up to 70% of the pay for signed-off shifts now, for a flat fee. The payout follows within a minute")]
    public async Task<ActionResult<PayAdvanceModel>> CreatePayAdvance([FromRoute, Required] Guid clinicianId, [FromBody, Required] RequestPayAdvanceModel model)
        => CreatedModel(await _mediator.Send(new RequestAdvanceEarningsCommand(clinicianId, model)));
}
