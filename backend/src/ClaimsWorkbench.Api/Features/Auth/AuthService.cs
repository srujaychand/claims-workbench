using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Logging;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Domain;
using Microsoft.AspNetCore.Identity;

namespace ClaimsWorkbench.Api.Features.Auth;

public interface IAuthService
{
    Task<ServiceResult<LoginResponse>> LoginAsync(LoginRequest request);
    Task<ServiceResult<UserDto>> GetCurrentUserAsync(CurrentUser currentUser);
}

/// <summary>
/// Login and current-user lookup. Identity's <see cref="UserManager{TUser}"/> is the data layer for users
/// (CLAUDE.md §4), so there is no separate user repository.
/// </summary>
public sealed partial class AuthService(
    UserManager<AppUser> users,
    ITokenService tokens,
    ILogger<AuthService> logger) : IAuthService
{
    /// <summary>The same error for every failure: never say which part was wrong.</summary>
    private static readonly ServiceError InvalidCredentials = new(ErrorKind.Unauthorized, "Invalid email or password.");

    public async Task<ServiceResult<LoginResponse>> LoginAsync(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null)
            return Failed(request.Email, "unknown user");

        // Identity lockout: repeated failures lock the account for a short period.
        if (await users.IsLockedOutAsync(user))
            return Failed(request.Email, "locked out");

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            return Failed(request.Email, "wrong password");
        }

        var role = await GetRoleAsync(user);
        if (role is null)
            return Failed(request.Email, "no role");

        await users.ResetAccessFailedCountAsync(user);
        var token = tokens.Issue(user, role);
        LogLoginSucceeded(logger, user.Id);

        return new LoginResponse(token.AccessToken, token.ExpiresAt, ToDto(user, role));
    }

    public async Task<ServiceResult<UserDto>> GetCurrentUserAsync(CurrentUser currentUser)
    {
        var user = await users.FindByIdAsync(currentUser.Id.ToString());
        var role = user is null ? null : await GetRoleAsync(user);
        if (user is null || role is null)
            return new ServiceError(ErrorKind.Unauthorized, "User no longer exists.");

        return ToDto(user, role);
    }

    private ServiceError Failed(string email, string reason)
    {
        LogLoginFailed(logger, Pii.MaskEmail(email), reason);
        return InvalidCredentials;
    }

    private async Task<string?> GetRoleAsync(AppUser user) =>
        (await users.GetRolesAsync(user)).FirstOrDefault(r => r is Roles.Adjuster or Roles.Supervisor);

    private static UserDto ToDto(AppUser user, string role) => new(user.Id, user.FullName, user.Email ?? "", role);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} logged in")]
    private static partial void LogLoginSucceeded(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Login failed for {MaskedEmail}: {Reason}")]
    private static partial void LogLoginFailed(ILogger logger, string maskedEmail, string reason);
}
