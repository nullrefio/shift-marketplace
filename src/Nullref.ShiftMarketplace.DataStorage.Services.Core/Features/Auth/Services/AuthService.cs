using Nullref.Common.ModelBases.Exceptions;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Auth.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Auth.Services;

public interface IAuthService
{
    [CommandMethod]
    Task<TokenResultModel> Login(LoginModel model);
    [QueryMethod]
    Task<CurrentUserModel> GetCurrent();
    [CommandMethod]
    Task ChangePassword(ChangePasswordModel model);
}

/// <summary>Local email-and-password sign-in for every account type, and the signed-in account's own profile.</summary>
/// <remarks>
/// A wrong password, an unknown address and a disabled account all give the same
/// <see cref="UnauthorizedException"/>, so the endpoint is not an oracle for which addresses exist.
/// An unknown address still pays for one password hash, so response time does not give it away either.
/// There is no self-service reset in this version: an Admin sets a new password (known gap, see AGENTS.md).
/// </remarks>
[ScopedLifetime]
public class AuthService : ServiceBase, IAuthService
{
    // Hash of a throwaway string, verified against when the address is unknown (timing parity).
    private static readonly string s_decoyHash = PasswordHasher.Hash("decoy-password-1");

    private readonly ITokenService _tokenService;

    public AuthService(IServiceConfiguration serviceConfiguration, ITokenService tokenService)
        : base(serviceConfiguration)
    {
        _tokenService = tokenService.ThrowIfArgumentNull();
    }

    public async Task<TokenResultModel> Login(LoginModel model)
    {
        model.Validate();

        var user = await _context.AppUser
            .FirstOrDefaultAsync(x => x.Email == model.Email);

        var hash = user?.PasswordHash ?? s_decoyHash;
        var passwordOk = PasswordHasher.Verify(model.Password, hash);

        if (user is null || !user.IsActive || !passwordOk)
            throw new UnauthorizedException();

        var now = _dateService.CurrentDate;
        user.LastLoginTimestamp = now;
        await _context.SaveChangesAsync();

        var (token, expiresAt) = _tokenService.Create(user.Id, user.Email, now);

        return new TokenResultModel
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAt.ToLocalDateTime(),
            Role = user.Role.ToString(),
            UserId = user.Id,
            DisplayName = user.DisplayName,
        };
    }

    public async Task<CurrentUserModel> GetCurrent()
    {
        var user = await GetCaller();

        return new CurrentUserModel
        {
            UserId = user.Id,
            Email = user.Email,
            DisplayName = user.DisplayName,
            Role = user.Role,
            Permissions = RolePermissions.For(user.Role).ToList(),
            ClinicianId = await GetCallerClinicianId(),
            FacilityId = await GetCallerFacilityId(),
        };
    }

    public async Task ChangePassword(ChangePasswordModel model)
    {
        model.Validate();

        var user = await _context.AppUser
            .FirstOrDefaultAsync(x => x.Id == _userContextService.UserId && x.IsActive);

        if (user is null)
            throw new UnauthorizedException();

        if (!PasswordHasher.Verify(model.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedException();

        user.PasswordHash = PasswordHasher.Hash(model.NewPassword);
        await _context.SaveChangesAsync();
    }
}
