using Microsoft.AspNetCore.RateLimiting;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Auth.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Auth.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Auth.Queries;
using Nullref.ShiftMarketplace.WebsiteApi.Startup;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Sign-in and the signed-in account")]
public class AuthController : AppControllerBase
{
    public AuthController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "auth";
    internal const string LoginPath = "login";
    internal const string MePath = "me";
    internal const string PasswordPath = "password";

    [HttpPost(LoginPath)]
    [AllowAnonymous]
    [HasPermissionSkipValidate]
    [EnableRateLimiting(RateLimitSettings.LoginPolicy)]
    [SwaggerOperation(Summary = "Sign in with email and password")]
    public async Task<ActionResult<TokenResultModel>> ExecuteLogin([FromBody, Required] LoginModel model)
        => Ok(await _mediator.Send(new LoginAuthCommand(model)));

    [HttpGet(MePath)]
    [HasPermissionSkipValidate]
    [SwaggerOperation(Summary = "Get the signed-in account, its permissions and its scope")]
    public async Task<ActionResult<CurrentUserModel>> GetMe()
        => Ok(await _mediator.Send(new GetCurrentAuthQuery()));

    [HttpPut(PasswordPath)]
    [HasPermissionSkipValidate]
    [SwaggerOperation(Summary = "Change the signed-in account's password")]
    public async Task<ActionResult> UpdatePasswordNoReturn([FromBody, Required] ChangePasswordModel model)
    {
        await _mediator.Send(new ChangePasswordAuthCommand(model));
        return NoContent();
    }
}
