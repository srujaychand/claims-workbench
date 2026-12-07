using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

[Route("api/v1/auth")]
public sealed class AuthController(IAuthService auth) : ApiControllerBase
{
    /// <summary>Exchanges email + password for a 60-minute access token. Failures are a generic 401.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request) =>
        ToActionResult(await auth.LoginAsync(request), Ok);

    /// <summary>The current user, identified by the token only.</summary>
    [HttpGet("me")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Me() =>
        ToActionResult(await auth.GetCurrentUserAsync(HttpContext.GetCurrentUser()), Ok);
}
