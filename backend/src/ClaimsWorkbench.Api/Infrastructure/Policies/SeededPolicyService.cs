using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Infrastructure.Policies;

/// <summary><see cref="IPolicyService"/> backed by the seeded <c>Policies</c> table.</summary>
public sealed class SeededPolicyService(ClaimsDbContext db) : IPolicyService
{
    public Task<Policy?> GetPolicyAsync(Guid policyId, CancellationToken ct) =>
        db.Policies.AsNoTracking().FirstOrDefaultAsync(p => p.Id == policyId, ct);
}
