using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.BusinessReview.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/facility/{{facilityId:guid}}/{ControllerMainPath}")]
[SwaggerTag("The monthly business review: one printable page, a PDF, and an email to the facility's managers")]
public class BusinessReviewController : AppControllerBase
{
    public BusinessReviewController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "business-review";
    internal const string MonthPath = "{month}";
    internal const string PdfPath = "{month}/pdf";
    internal const string EmailPath = "{month}/email";

    [HttpGet(MonthPath)]
    [HasPermission(PermissionConstants.BusinessReviewView)]
    [SwaggerOperation(Summary = "The business review for one month, written yyyy-MM")]
    public async Task<ActionResult<BusinessReviewModel>> GetBusinessReview([FromRoute, Required] Guid facilityId, [FromRoute, Required] string month)
        => Ok(await _mediator.Send(new GetBusinessReviewQuery(facilityId, month)));

    [HttpGet(PdfPath)]
    [HasPermission(PermissionConstants.BusinessReviewView)]
    [SwaggerOperation(Summary = "The business review as a PDF file")]
    public async Task<IActionResult> GetFileBusinessReview([FromRoute, Required] Guid facilityId, [FromRoute, Required] string month)
    {
        var file = await _mediator.Send(new PdfBusinessReviewQuery(facilityId, month));
        return File(file.Content, "application/pdf", file.FileName);
    }

    [HttpPost(EmailPath)]
    [HasPermission(PermissionConstants.BusinessReviewView)]
    [SwaggerOperation(Summary = "Email the business review to the facility's managers")]
    public async Task<ActionResult<BusinessReviewEmailModel>> ExecuteBusinessReviewEmail([FromRoute, Required] Guid facilityId, [FromRoute, Required] string month)
        => Ok(await _mediator.Send(new EmailBusinessReviewCommand(facilityId, month)));
}
