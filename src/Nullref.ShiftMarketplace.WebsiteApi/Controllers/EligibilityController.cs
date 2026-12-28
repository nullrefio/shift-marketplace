using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Eligibility.Queries;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Shift.Models;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Who can work which shift, and why not")]
public class EligibilityController : AppControllerBase
{
    public EligibilityController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "eligibility";

    [HttpGet("shifts-for-me")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "The open shifts the signed-in clinician is eligible for")]
    public async Task<ActionResult<PaginatedResponseModel<ShiftModel, ShiftsForMeFilterModel>>> GetShiftsForMe([FromQuery, Required] ShiftsForMeFilterModel paging)
        => Ok(await _mediator.Send(new ListForMeEligibilityQuery(paging)));

    [HttpGet("shift/{shiftId:guid}/mine")]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Which requirements of a shift the signed-in clinician meets")]
    public async Task<ActionResult<EligibilityResultModel>> GetMyEligibility([FromRoute, Required] Guid shiftId)
        => Ok(await _mediator.Send(new ExplainMineEligibilityQuery(shiftId)));

    [HttpGet("shift/{shiftId:guid}/clinician/{clinicianId:guid}")]
    [HasPermission(PermissionConstants.EligibilityExplain)]
    [SwaggerOperation(Summary = "Why a clinician was or was not offered a shift (agency staff)")]
    public async Task<ActionResult<EligibilityResultModel>> GetEligibility([FromRoute, Required] Guid shiftId, [FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new ExplainEligibilityQuery(shiftId, clinicianId)));

    [HttpGet("shift/{shiftId:guid}/clinicians")]
    [HasPermission(PermissionConstants.ShiftView)]
    [SwaggerOperation(Summary = "Who could work this shift")]
    public async Task<ActionResult<List<EligibleClinicianModel>>> GetEligibleClinicians([FromRoute, Required] Guid shiftId)
        => Ok(await _mediator.Send(new ListEligibleCliniciansEligibilityQuery(shiftId)));
}
