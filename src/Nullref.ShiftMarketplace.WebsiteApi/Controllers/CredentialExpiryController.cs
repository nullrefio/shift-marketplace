using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Credentials that are about to run out")]
public class CredentialExpiryController : AppControllerBase
{
    public CredentialExpiryController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "credential-expiry";

    internal const string SummaryPath = "summary";

    [HttpGet("")]
    [HasPermission(PermissionConstants.ClinicianView)]
    [SwaggerOperation(Summary = "Credentials expiring within 30, 60 or 90 days, soonest first, with the confirmed shifts that start after they run out")]
    public async Task<ActionResult<PaginatedResponseModel<CredentialExpiryRowModel, CredentialExpiryFilterModel>>> GetCredentialExpiry([FromQuery, Required] CredentialExpiryFilterModel filter)
        => Ok(await _mediator.Send(new ListCredentialExpiryQuery(filter)));

    [HttpGet(SummaryPath)]
    [HasPermission(PermissionConstants.ClinicianView)]
    [SwaggerOperation(Summary = "How many credentials run out within 30, 60 and 90 days, and how many booked shifts that puts at risk")]
    public async Task<ActionResult<CredentialExpiryModel>> GetCredentialExpirySummary([FromQuery, Required] CredentialExpiryFilterModel filter)
        => Ok(await _mediator.Send(new GetSummaryCredentialExpiryQuery(filter)));
}
