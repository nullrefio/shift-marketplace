using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Auth.Services;

public interface ITokenService
{
    (string AccessToken, DateTime ExpiresAt) Create(Guid userId, string email, DateTime now);
}

/// <summary>
/// Issues locally signed JWTs; no third-party identity provider is involved. The JwtBearer
/// middleware in the API verifies them with the same <see cref="JwtSettings"/>.
/// </summary>
/// <remarks>
/// The token carries the user id and the email only. It carries no role, no permissions and no
/// facility ids: every service re-derives those from the database, so a stale token can never
/// carry stale authority.
/// </remarks>
[ScopedLifetime]
public class TokenService : ITokenService
{
    private readonly JwtSettings _settings;

    public TokenService(JwtSettings settings)
    {
        _settings = settings.ThrowIfArgumentNull();
    }

    public (string AccessToken, DateTime ExpiresAt) Create(Guid userId, string email, DateTime now)
    {
        var expiresAt = now.AddDays(_settings.ExpirationDays <= 0 ? 30 : _settings.ExpirationDays);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
