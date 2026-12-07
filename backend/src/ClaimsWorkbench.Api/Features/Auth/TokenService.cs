using System.Security.Claims;
using SecurityClaim = System.Security.Claims.Claim;
using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Domain;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ClaimsWorkbench.Api.Features.Auth;

public sealed record IssuedToken(string AccessToken, DateTime ExpiresAt);

public interface ITokenService
{
    IssuedToken Issue(AppUser user, string role);
}

/// <summary>Issues short-lived HS256 access tokens. No refresh tokens (known gap, docs/FUTURE.md).</summary>
public sealed class TokenService(JwtOptions options, TimeProvider clock) : ITokenService
{
    public IssuedToken Issue(AppUser user, string role)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddMinutes(options.ExpiryMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = options.Issuer,
            Audience = options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            Subject = new ClaimsIdentity(
            [
                new SecurityClaim(TokenClaims.UserId, user.Id.ToString()),
                new SecurityClaim(TokenClaims.Name, user.FullName),
                new SecurityClaim(TokenClaims.Email, user.Email ?? ""),
                new SecurityClaim(TokenClaims.Role, role),
                new SecurityClaim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            ]),
            SigningCredentials = new SigningCredentials(options.SecurityKey, SecurityAlgorithms.HmacSha256),
        };

        return new IssuedToken(new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }

    /// <summary>Validation rules shared by the JWT bearer handler and tests.</summary>
    public static TokenValidationParameters ValidationParameters(JwtOptions options) => new()
    {
        ValidIssuer = options.Issuer,
        ValidAudience = options.Audience,
        IssuerSigningKey = options.SecurityKey,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateIssuerSigningKey = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = TokenClaims.Name,
        RoleClaimType = TokenClaims.Role,
    };
}
