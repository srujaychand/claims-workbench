using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// The policy administration system, an outside system (CLAUDE.md §4). Today it reads the seeded policy
/// snapshots; a real integration would replace the implementation, not the callers.
/// </summary>
public interface IPolicyService
{
    Task<Policy?> GetPolicyAsync(Guid policyId, CancellationToken ct);
}
