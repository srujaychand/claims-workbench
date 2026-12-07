using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>Read access to users in the Adjuster role.</summary>
public interface IAdjusterRepository
{
    /// <summary>The user if they exist and are in the Adjuster role; otherwise null.</summary>
    Task<AppUser?> GetAdjusterAsync(Guid userId, CancellationToken ct);

    /// <summary>Id and display name of any user, or null if they don't exist.</summary>
    Task<UserRef?> GetUserRefAsync(Guid userId, CancellationToken ct);

    /// <summary>Every user in the Adjuster role with their open (not Closed) claim count, ordered by name.</summary>
    Task<IReadOnlyList<AdjusterRow>> GetAdjustersAsync(CancellationToken ct);
}
