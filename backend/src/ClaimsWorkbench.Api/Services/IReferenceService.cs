using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;

namespace ClaimsWorkbench.Api.Services;

/// <summary>Reference data for dropdowns: repairers and adjusters.</summary>
public interface IReferenceService
{
    /// <summary>All repairers, or one market's. Any authenticated user.</summary>
    Task<ServiceResult<IReadOnlyList<RepairerDto>>> GetRepairersAsync(Market? market, CancellationToken ct);

    /// <summary>Adjusters with their open claim counts. Supervisor only.</summary>
    Task<ServiceResult<IReadOnlyList<AdjusterDto>>> GetAdjustersAsync(CurrentUser user, CancellationToken ct);
}
