using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Services;

public sealed record IssuedToken(string AccessToken, DateTime ExpiresAt);

/// <summary>Issues access tokens for an authenticated user.</summary>
public interface ITokenService
{
    IssuedToken Issue(AppUser user, string role);
}
