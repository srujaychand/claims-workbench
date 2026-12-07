using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

/// <summary>Sign-in, sign-out and the current user. The token travels in an HttpOnly cookie (HTTP concern, so here).</summary>
[Route("api/v1/auth")]
public sealed class AuthController(IAuthService auth, JwtOptions jwt) : ApiControllerBase
{
    /// <summary>Signs in: sets the HttpOnly session cookie (60 minutes). Failures are a generic 401.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request) =>
        ToActionResult(await auth.LoginAsync(request), result =>
        {
            AuthCookie.Append(Response, result.Token, jwt.CookieSecure);
            return Ok(new LoginResponse(result.Token.ExpiresAt, result.User));
        });

    /// <summary>Signs out: clears the session cookie. Works even if the session has already expired.</summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout()
    {
        AuthCookie.Delete(Response, jwt.CookieSecure);
        return NoContent();
    }

    /// <summary>The current user, identified by the session only.</summary>
    [HttpGet("me")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Me() =>
        ToActionResult(await auth.GetCurrentUserAsync(HttpContext.GetCurrentUser()), Ok);
}
