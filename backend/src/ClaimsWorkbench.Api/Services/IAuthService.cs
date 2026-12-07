using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Dtos;

namespace ClaimsWorkbench.Api.Services;

/// <summary>A successful login: the issued token (for the controller to put in a cookie) and the user.</summary>
public sealed record LoginResult(IssuedToken Token, UserDto User);

/// <summary>Login and current-user lookup. No HTTP concerns: the controller decides how the token travels.</summary>
public interface IAuthService
{
    Task<ServiceResult<LoginResult>> LoginAsync(LoginRequest request);
    Task<ServiceResult<UserDto>> GetCurrentUserAsync(CurrentUser currentUser);
}
