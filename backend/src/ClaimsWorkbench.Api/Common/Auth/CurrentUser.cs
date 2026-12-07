using System.Security.Claims;
using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Common.Auth;

/// <summary>
/// The authenticated caller, taken from the validated JWT only. IDs in requests never establish identity
/// (CLAUDE.md §8).
/// </summary>
public sealed record CurrentUser(Guid Id, string Role)
{
    public bool IsSupervisor => Role == Roles.Supervisor;
    public bool IsAdjuster => Role == Roles.Adjuster;

    /// <summary>Null when the principal is anonymous or the token lacks a valid subject/role.</summary>
    public static CurrentUser? From(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true) return null;
        var role = principal.FindFirstValue(TokenClaims.Role);
        return Guid.TryParse(principal.FindFirstValue(TokenClaims.UserId), out var id) && role is Roles.Adjuster or Roles.Supervisor
            ? new CurrentUser(id, role)
            : null;
    }
}

public static class CurrentUserExtensions
{
    /// <summary>
    /// The current user for an endpoint behind the authentication fallback policy. Throws if called on an
    /// anonymous request, which would be a programming error, not a client error.
    /// </summary>
    public static CurrentUser GetCurrentUser(this HttpContext context) =>
        CurrentUser.From(context.User)
        ?? throw new InvalidOperationException("No authenticated user on a request that requires one.");

    /// <summary>The user ID for logging, or null when anonymous.</summary>
    public static string? GetUserIdOrNull(this ClaimsPrincipal principal) =>
        principal.Identity?.IsAuthenticated == true ? principal.FindFirstValue(TokenClaims.UserId) : null;
}
