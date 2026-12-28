using System.Security.Claims;
using Nullref.ShiftMarketplace.DataStorage.Services.Core;

namespace Nullref.ShiftMarketplace.WebsiteApi.Middleware;

/// <summary>
/// Copies the validated bearer token's account id onto the request's <see cref="UserContextModel"/>, once, so no
/// controller or service ever takes the caller as an argument. Must run after <c>UseAuthentication</c> and before
/// <c>UseAuthorization</c>. An anonymous request leaves the id at <see cref="Guid.Empty"/>, which matches no account.
/// </summary>
public class UserContextMiddleware
{
    private readonly RequestDelegate _next;

    public UserContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context, UserContextModel userContext)
    {
        var id = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.User.FindFirstValue("sub");
        if (Guid.TryParse(id, out var userId))
            userContext.UserId = userId;

        userContext.IpAddress = context.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        userContext.TrackingId = Guid.TryParse(context.TraceIdentifier, out var tracking) ? tracking : Guid.NewGuid();

        await _next(context);
    }
}
