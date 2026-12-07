using ClaimsWorkbench.Api.Services;

namespace ClaimsWorkbench.Api.Common.Auth;

/// <summary>
/// The access token travels in an HttpOnly cookie, so browser scripts can never read it (CLAUDE.md §8).
/// SameSite=Strict keeps it off cross-site requests (CSRF protection); the Angular dev origin
/// (localhost:4200) and the API (localhost:5080) are the same site, so it is still sent there.
/// </summary>
public static class AuthCookie
{
    public const string Name = "pv_access";

    public static void Append(HttpResponse response, IssuedToken token, bool secure) =>
        response.Cookies.Append(Name, token.AccessToken, Options(secure, token.ExpiresAt));

    public static void Delete(HttpResponse response, bool secure) =>
        response.Cookies.Delete(Name, Options(secure, expires: null));

    /// <summary>
    /// For the JWT bearer handler: use the cookie when the request has no Authorization header.
    /// The header still works, for tests and tools.
    /// </summary>
    public static Task ReadToken(Microsoft.AspNetCore.Authentication.JwtBearer.MessageReceivedContext context)
    {
        if (!context.Request.Headers.ContainsKey("Authorization")
            && context.Request.Cookies.TryGetValue(Name, out var token) && !string.IsNullOrEmpty(token))
        {
            context.Token = token;
        }
        return Task.CompletedTask;
    }

    private static CookieOptions Options(bool secure, DateTime? expires) => new()
    {
        HttpOnly = true,
        Secure = secure,
        SameSite = SameSiteMode.Strict,
        Path = "/api",
        Expires = expires,
        IsEssential = true,
    };
}
