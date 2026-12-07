using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Paging;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Mappers;
using ClaimsWorkbench.Api.Repositories;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Claim business logic: who may see which claims, query validation, computed flags and DTO mapping.
/// Data access goes through <see cref="IClaimRepository"/> and <see cref="IPolicyService"/>.
/// </summary>
public sealed class ClaimService(
    IClaimRepository claims,
    IPolicyService policies,
    TimeProvider clock) : IClaimService
{
    private const string Unassigned = "unassigned";

    private static readonly Dictionary<string, ClaimSortField> SortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        ["slaDueDate"] = ClaimSortField.SlaDueDate,
        ["priority"] = ClaimSortField.Priority,
        ["reportedAt"] = ClaimSortField.ReportedAt,
        ["claimNumber"] = ClaimSortField.ClaimNumber,
        ["estimatedAmount"] = ClaimSortField.EstimatedAmount,
    };

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<ServiceResult<PagedResult<ClaimListItemDto>>> GetCaseloadAsync(CurrentUser user, CaseloadQuery query, CancellationToken ct)
    {
        var scope = BuildScope(user, query.AssignedTo);
        if (!scope.IsSuccess) return scope.Error!;

        var sort = ParseSort(query.Sort);
        if (!sort.IsSuccess) return sort.Error!;

        var now = Now;
        var filter = new CaseloadFilter(
            scope.Value!,
            query.Status ?? [],
            query.Market ?? [],
            query.LossType,
            query.Priority ?? [],
            query.SlaOverdue,
            query.Search,
            sort.Value.Field,
            sort.Value.Descending,
            query.Page,
            query.PageSize,
            now);

        var (rows, total) = await claims.GetCaseloadPageAsync(filter, ct);
        var items = rows.Select(r => ClaimMapper.ToListItem(r, now)).ToList();
        return new PagedResult<ClaimListItemDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<ServiceResult<ClaimSummaryDto>> GetSummaryAsync(CurrentUser user, string? assignedTo, CancellationToken ct)
    {
        var scope = BuildScope(user, assignedTo);
        if (!scope.IsSuccess) return scope.Error!;

        // Aggregated in memory over a narrow projection: a caseload is at most a few hundred open claims.
        var rows = await claims.GetSummaryRowsAsync(scope.Value!, ct);
        var now = Now;
        var open = rows.Where(r => r.Status != ClaimStatus.Closed).ToList();

        return new ClaimSummaryDto(
            Open: open.Count,
            SlaOverdue: open.Count(r => ClaimRules.IsSlaOverdue(r.Status, r.SlaDueDate, now)),
            DueIn48h: open.Count(r => ClaimRules.IsDueWithin48Hours(r.Status, r.SlaDueDate, now)),
            AwaitingMe: open.Count(r => ClaimRules.IsAwaitingAdjuster(r.Status) || r.UnreadMessageCount > 0),
            AwaitingOthers: open.Count(r => r.Status == ClaimStatus.AwaitingInfo),
            UnreadMessages: rows.Sum(r => r.UnreadMessageCount));
    }

    public async Task<ServiceResult<ClaimDetailDto>> GetDetailAsync(CurrentUser user, Guid claimId, CancellationToken ct)
    {
        var data = await claims.GetDetailAsync(claimId, ct);
        if (data is null) return ClaimErrors.NotFound(claimId);

        var denied = ClaimAccess.Check(user, data.Claim.AssignedAdjusterId, data.Claim.ClaimNumber);
        if (denied is not null) return denied;

        return await ToDetailAsync(data, ct);
    }

    private async Task<ServiceResult<ClaimDetailDto>> ToDetailAsync(ClaimDetailData data, CancellationToken ct)
    {
        var policy = await policies.GetPolicyAsync(data.Claim.PolicyId, ct)
            ?? throw new InvalidOperationException($"Policy {data.Claim.PolicyId} for claim {data.Claim.Id} is missing.");

        // Anyone who passed the access check may perform the lifecycle moves (contract §2), so the
        // state machine's targets are already "filtered for the current user".
        var allowed = ClaimStateMachine.TransitionTargets(data.Claim.Status);
        return ClaimMapper.ToDetail(data, policy, allowed, Now);
    }

    /// <summary>Adjusters always see only their own claims; supervisors may narrow with assignedTo.</summary>
    private static ServiceResult<ClaimScope> BuildScope(CurrentUser user, string? assignedTo)
    {
        if (!user.IsSupervisor || string.IsNullOrWhiteSpace(assignedTo))
            return new ClaimScope(ClaimAccess.CaseloadScope(user));

        if (assignedTo.Equals(Unassigned, StringComparison.OrdinalIgnoreCase))
            return new ClaimScope(null, UnassignedOnly: true);

        return Guid.TryParse(assignedTo, out var adjusterId)
            ? new ClaimScope(null, AssignedToAdjusterId: adjusterId)
            : ServiceErrors.Validation("assignedTo", "assignedTo must be an adjuster ID or 'unassigned'.");
    }

    private static ServiceResult<(ClaimSortField Field, bool Descending)> ParseSort(string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort)) return (ClaimSortField.SlaDueDate, false);

        var descending = sort.StartsWith('-');
        var name = descending ? sort[1..] : sort;
        return SortFields.TryGetValue(name, out var field)
            ? (field, descending)
            : ServiceErrors.Validation("sort", $"Unknown sort '{sort}'. Use one of: {string.Join(", ", SortFields.Keys)}, optionally prefixed with '-'.");
    }
}
