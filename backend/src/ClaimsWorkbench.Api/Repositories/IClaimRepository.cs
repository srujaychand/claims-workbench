namespace ClaimsWorkbench.Api.Repositories;

/// <summary>Data access for claims (CLAUDE.md §4). Use-case specific; no business rules.</summary>
public interface IClaimRepository
{
    Task<(IReadOnlyList<ClaimListRow> Rows, int TotalCount)> GetCaseloadPageAsync(CaseloadFilter filter, CancellationToken ct);

    Task<IReadOnlyList<ClaimSummaryRow>> GetSummaryRowsAsync(ClaimScope scope, CancellationToken ct);

    /// <summary>Read-only claim with assigned adjuster and computed values, or null if it doesn't exist.</summary>
    Task<ClaimDetailData?> GetDetailAsync(Guid claimId, CancellationToken ct);
}
