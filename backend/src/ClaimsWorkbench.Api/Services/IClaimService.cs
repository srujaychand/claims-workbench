using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Paging;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Dtos;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Claim use cases. The current user always comes from the token, never from the request.
/// Changing methods take the version the client last saw (from <c>If-Match</c>) for optimistic concurrency.
/// </summary>
public interface IClaimService
{
    Task<ServiceResult<PagedResult<ClaimListItemDto>>> GetCaseloadAsync(CurrentUser user, CaseloadQuery query, CancellationToken ct);
    Task<ServiceResult<ClaimSummaryDto>> GetSummaryAsync(CurrentUser user, string? assignedTo, CancellationToken ct);
    Task<ServiceResult<ClaimDetailDto>> GetDetailAsync(CurrentUser user, Guid claimId, CancellationToken ct);

    Task<ServiceResult<ClaimDetailDto>> UpdateAsync(CurrentUser user, Guid claimId, uint expectedVersion, UpdateClaimRequest request, CancellationToken ct);
    Task<ServiceResult<ClaimDetailDto>> TransitionAsync(CurrentUser user, Guid claimId, uint expectedVersion, TransitionRequest request, CancellationToken ct);
    Task<ServiceResult<ClaimDetailDto>> AssignAsync(CurrentUser user, Guid claimId, uint expectedVersion, AssignRequest request, CancellationToken ct);
}
