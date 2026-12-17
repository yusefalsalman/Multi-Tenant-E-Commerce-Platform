using System.Globalization;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MultiTenantCommerce.Api.Auth;

public sealed record AccessTokenResponse(string AccessToken, DateTime ExpiresAt);

public sealed class JwtAccessTokenIssuer(string issuer, string audience, SymmetricSecurityKey signingKey)
{
    public AccessTokenResponse Issue(int userId, IReadOnlyList<string> roles)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(15);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = now,
            Expires = expiresAt,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = userId.ToString(CultureInfo.InvariantCulture),
                ["jti"] = Guid.NewGuid().ToString("N"),
                ["role"] = roles.ToArray()
            },
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)
        });

        return new AccessTokenResponse(token, expiresAt);
    }
}