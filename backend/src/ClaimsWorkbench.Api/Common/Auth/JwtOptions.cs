using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace ClaimsWorkbench.Api.Common.Auth;

/// <summary>
/// JWT settings from the "Jwt" configuration section. The signing key comes from configuration or the
/// environment (<c>Jwt__SigningKey</c>); the only literal key is the dev-only one in appsettings.Development.json.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    private const int MinKeyBytes = 32;   // HS256 needs at least 256 bits

    public string Issuer { get; init; } = "";
    public string Audience { get; init; } = "";
    public int ExpiryMinutes { get; init; } = 60;
    public string SigningKey { get; init; } = "";

    /// <summary>
    /// Whether the auth cookie is marked Secure (HTTPS only). True unless configured otherwise; only
    /// Development turns it off, because the dev API runs on plain HTTP.
    /// </summary>
    public bool CookieSecure { get; init; } = true;

    public SymmetricSecurityKey SecurityKey => new(Encoding.UTF8.GetBytes(SigningKey));

    /// <summary>Fails fast at startup instead of issuing weak or unverifiable tokens.</summary>
    public static JwtOptions FromConfiguration(IConfiguration configuration)
    {
        var options = configuration.GetSection(SectionName).Get<JwtOptions>() ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(options.Issuer) || string.IsNullOrWhiteSpace(options.Audience))
            throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience must be configured.");
        if (Encoding.UTF8.GetByteCount(options.SigningKey) < MinKeyBytes)
            throw new InvalidOperationException($"Jwt:SigningKey must be configured and at least {MinKeyBytes} bytes long.");
        if (options.ExpiryMinutes is < 1 or > 60)
            throw new InvalidOperationException("Jwt:ExpiryMinutes must be between 1 and 60.");
        return options;
    }
}

/// <summary>Claim names used in our tokens. Inbound claim mapping is off, so these are read as-is.</summary>
public static class TokenClaims
{
    public const string UserId = "sub";
    public const string Name = "name";
    public const string Email = "email";
    public const string Role = "role";
}
