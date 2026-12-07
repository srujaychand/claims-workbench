using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>Data access for the claim timeline. Activities are append-only: no update or delete methods.</summary>
public interface IActivityRepository
{
    /// <summary>All activities of a claim, newest first.</summary>
    Task<IReadOnlyList<ActivityRow>> GetForClaimAsync(Guid claimId, CancellationToken ct);

    Task<ActivityRow?> GetAsync(Guid activityId, CancellationToken ct);

    /// <summary>Inserts the activity and saves.</summary>
    Task AddAsync(ClaimActivity activity, CancellationToken ct);
}
