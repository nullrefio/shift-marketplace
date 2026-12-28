using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.RateCard.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.RateCard.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.RateCard.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/facility/{{facilityId:guid}}/{ControllerMainPath}")]
[SwaggerTag("Bill and pay rate cards")]
public class RateCardController : AppControllerBase
{
    public RateCardController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "rate-card";

    [HttpGet]
    [HasPermission(PermissionConstants.PayRateView, PermissionConstants.BillRateView)]
    [SwaggerOperation(Summary = "List a facility's rate cards (each caller sees only the rates they may)")]
    public async Task<ActionResult<List<RateCardModel>>> GetRateCards([FromRoute, Required] Guid facilityId)
        => Ok(await _mediator.Send(new ListRateCardQuery(facilityId)));

    [HttpPost]
    [HasPermission(PermissionConstants.RateCardManage)]
    [SwaggerOperation(Summary = "Create a rate card")]
    public async Task<ActionResult<RateCardModel>> CreateRateCard([FromRoute, Required] Guid facilityId, [FromBody, Required] SaveRateCardModel model)
        => CreatedModel(await _mediator.Send(new CreateRateCardCommand(facilityId, model)));

    [HttpPut("{rateCardId:guid}")]
    [HasPermission(PermissionConstants.RateCardManage)]
    [SwaggerOperation(Summary = "Update a rate card")]
    public async Task<ActionResult<RateCardModel>> UpdateRateCard([FromRoute, Required] Guid facilityId, [FromRoute, Required] Guid rateCardId, [FromBody, Required] SaveRateCardModel model)
        => Ok(await _mediator.Send(new UpdateRateCardCommand(facilityId, rateCardId, model)));
}
