using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>Data access for claims (CLAUDE.md §4). Use-case specific; no business rules.</summary>
public interface IClaimRepository
{
    Task<(IReadOnlyList<ClaimListRow> Rows, int TotalCount)> GetCaseloadPageAsync(CaseloadFilter filter, CancellationToken ct);

    Task<IReadOnlyList<ClaimSummaryRow>> GetSummaryRowsAsync(ClaimScope scope, CancellationToken ct);

    /// <summary>Read-only claim with assigned adjuster and computed values, or null if it doesn't exist.</summary>
    Task<ClaimDetailData?> GetDetailAsync(Guid claimId, CancellationToken ct);

    /// <summary>
    /// The few fields needed to authorise work on a claim's children (notes, documents, messages),
    /// or null if the claim doesn't exist.
    /// </summary>
    Task<ClaimAccessRow?> GetAccessRowAsync(Guid claimId, CancellationToken ct);

    /// <summary>The claim, tracked for changes (no navigations loaded), or null if it doesn't exist.</summary>
    Task<Claim?> GetForUpdateAsync(Guid claimId, CancellationToken ct);

    /// <summary>The claim's current version (xmin), or null if it doesn't exist.</summary>
    Task<uint?> GetVersionAsync(Guid claimId, CancellationToken ct);

    /// <summary>Queues an activity row; it is written by the next <see cref="TrySaveChangesAsync"/>.</summary>
    void AddActivity(ClaimActivity activity);

    /// <summary>
    /// Saves the claim change and its activities in one transaction. Returns false if the claim was changed
    /// by someone else since it was loaded (xmin no longer matches).
    /// </summary>
    Task<bool> TrySaveChangesAsync(CancellationToken ct);
}
