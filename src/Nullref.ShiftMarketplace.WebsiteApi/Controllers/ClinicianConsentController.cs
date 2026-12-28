using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Consent.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/clinician/{{clinicianId:guid}}/{ControllerMainPath}")]
[SwaggerTag("A clinician's text-message consent")]
public class ClinicianConsentController : AppControllerBase
{
    public ClinicianConsentController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "sms-consent";

    [HttpGet]
    [HasPermission(PermissionConstants.ClinicianView, PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Where the clinician's text consent stands, the wording, and the history (staff can read it)")]
    public async Task<ActionResult<SmsConsentModel>> GetSmsConsent([FromRoute, Required] Guid clinicianId)
        => Ok(await _mediator.Send(new GetSmsConsentQuery(clinicianId)));

    [HttpPut]
    [HasPermission(PermissionConstants.ShiftClaim)]
    [SwaggerOperation(Summary = "Turn texts on or off. Only the clinician can; staff are refused")]
    public async Task<ActionResult<SmsConsentModel>> UpdateSmsConsent([FromRoute, Required] Guid clinicianId, [FromBody, Required] SaveSmsConsentModel model)
        => Ok(await _mediator.Send(new SaveSmsConsentCommand(clinicianId, model)));
}
