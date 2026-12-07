using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Dtos;

namespace ClaimsWorkbench.Api.Services;

/// <summary>Login and current-user lookup.</summary>
public interface IAuthService
{
    Task<ServiceResult<LoginResponse>> LoginAsync(LoginRequest request);
    Task<ServiceResult<UserDto>> GetCurrentUserAsync(CurrentUser currentUser);
}
