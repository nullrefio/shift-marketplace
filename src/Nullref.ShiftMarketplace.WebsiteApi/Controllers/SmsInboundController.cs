using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.RateLimiting;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SmsInbound.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.SmsInbound.Models;
using Nullref.ShiftMarketplace.WebsiteApi.Startup;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route("api/v{version:apiVersion}/sms/inbound")]
[SwaggerTag("Texts sent to us by clinicians")]
public class SmsInboundController : AppControllerBase
{
    internal const string ControllerMainPath = "sms-inbound";
    internal const string SecretHeader = "X-Sms-Secret";

    private readonly SmsSettings _settings;

    public SmsInboundController(ILoggerFactory loggerFactory, IMediator mediator, SmsSettings settings)
        : base(loggerFactory, mediator)
    {
        _settings = settings.ThrowIfArgumentNull();
    }

    /// <summary>
    /// The SMS provider's inbound webhook. Public by necessity (the provider has no account), so it is rate limited, capped in size,
    /// idempotent on the provider's message id, and refused without the shared secret.
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [HasPermissionSkipValidate]
    [EnableRateLimiting(RateLimitSettings.SmsInboundPolicy)]
    [RequestSizeLimit(8192)]
    [SwaggerOperation(Summary = "Receive a text from a clinician (SMS provider webhook)")]
    public async Task<ActionResult<SmsInboundResultModel>> ExecuteSmsInbound([FromBody, Required] CreateInboundSmsModel model)
    {
        if (!SecretMatches())
            return Unauthorized();

        return Ok(await _mediator.Send(new ReceiveSmsInboundCommand(model)));
    }

    private bool SecretMatches()
    {
        var expected = _settings.InboundSecret;
        if (string.IsNullOrEmpty(expected) || !Request.Headers.TryGetValue(SecretHeader, out var sent))
            return false;

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(sent.ToString()), Encoding.UTF8.GetBytes(expected));
    }
}
