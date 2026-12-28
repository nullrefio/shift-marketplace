using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShortLink.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShortLink.Services;

public interface IShortLinkService
{
    [QueryMethod("Resolve")]
    Task<ShortLinkTargetModel> ResolveLink(string code);
}

/// <summary>
/// The shift behind the <c>/s/:code</c> link in a text message. The shift page still applies its own rules,
/// so a code shows nothing a person could not already open: this only says which shift.
/// </summary>
[ScopedLifetime]
public class ShortLinkService : ServiceBase, IShortLinkService
{
    public ShortLinkService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<ShortLinkTargetModel> ResolveLink(string code)
    {
        var caller = await GetCaller();
        if (!RolePermissions.Has(caller.Role, PermissionConstants.ShiftClaim) && !RolePermissions.Has(caller.Role, PermissionConstants.ShiftView))
            throw new ForbiddenException();

        var link = await _context.ShortLink.AsNoTracking().FirstOrDefaultAsync(x => x.Code == code).ThrowIfNotFoundAsync(nameof(_context.ShortLink));
        return new ShortLinkTargetModel { ShiftId = link.ShiftId };
    }
}
