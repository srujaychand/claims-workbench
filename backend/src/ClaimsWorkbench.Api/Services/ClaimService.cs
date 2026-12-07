using System.ComponentModel.DataAnnotations;
using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Paging;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Mappers;
using ClaimsWorkbench.Api.Repositories;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Claim business logic: who may see and change which claims, validation, the status lifecycle,
/// optimistic concurrency and the activity written with every change. Data access goes through
/// <see cref="IClaimRepository"/>, <see cref="IAdjusterRepository"/> and <see cref="IPolicyService"/>.
/// </summary>
public sealed partial class ClaimService(
    IClaimRepository claims,
    IAdjusterRepository adjusters,
    IPolicyService policies,
    TimeProvider clock,
    ILogger<ClaimService> logger) : IClaimService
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

    private static readonly EmailAddressAttribute EmailFormat = new();

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    // ------------------------------------------------------------------ reads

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

    // ------------------------------------------------------------------ changes

    public async Task<ServiceResult<ClaimDetailDto>> UpdateAsync(
        CurrentUser user, Guid claimId, uint expectedVersion, UpdateClaimRequest request, CancellationToken ct)
    {
        var loaded = await LoadForChangeAsync(user, claimId, expectedVersion, ct);
        if (!loaded.IsSuccess) return loaded.Error!;
        var claim = loaded.Value!;

        if (!ClaimRules.IsEditable(claim.Status))
            return ClaimErrors.NotEditable(claim.ClaimNumber, claim.Status);

        var edit = Normalise(request);
        var errors = ValidateEdit(claim, edit);
        if (errors.Count > 0) return ServiceErrors.Validation(errors);

        var changed = ApplyEdit(claim, edit);
        if (changed.Count == 0)
            return await ReloadDetailAsync(claimId, ct);   // nothing changed: no write, no activity, same version

        var now = Now;
        claims.AddActivity(ActivityFactory.ClaimUpdated(claim.Id, user.Id, now, changed));
        if (!await claims.TrySaveChangesAsync(ct))
            return ClaimErrors.VersionConflict(await claims.GetVersionAsync(claimId, ct));

        LogClaimUpdated(logger, claim.Id, changed.Count);
        return await ReloadDetailAsync(claimId, ct);
    }

    public async Task<ServiceResult<ClaimDetailDto>> TransitionAsync(
        CurrentUser user, Guid claimId, uint expectedVersion, TransitionRequest request, CancellationToken ct)
    {
        var loaded = await LoadForChangeAsync(user, claimId, expectedVersion, ct);
        if (!loaded.IsSuccess) return loaded.Error!;
        var claim = loaded.Value!;

        var policy = await GetPolicyAsync(claim.PolicyId, claim.Id, ct);
        var from = claim.Status;
        var to = request.ToStatus!.Value;
        var reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();

        switch (ClaimStateMachine.Validate(from, to, reason, request.ApprovedAmount, policy.CoverageLimitAmount))
        {
            case TransitionValidation.InvalidTransition invalid:
                return ClaimErrors.InvalidTransition(invalid);
            case TransitionValidation.Invalid invalid:
                return ServiceErrors.Validation(invalid.Errors);
        }
        if (request.ApprovedAmount is { } amount && !HasAtMostTwoDecimals(amount))
            return ServiceErrors.Validation("approvedAmount", "Approved amount can have at most 2 decimal places.");

        var now = Now;
        claim.Status = to;
        if (to == ClaimStatus.Approved) claim.ApprovedAmount = request.ApprovedAmount;
        if (to == ClaimStatus.Closed) claim.ClosedAt = now;

        var approved = to == ClaimStatus.Approved ? new MoneyData(claim.ApprovedAmount!.Value, claim.Currency) : null;
        claims.AddActivity(ActivityFactory.StatusChanged(claim.Id, user.Id, now, from, to, reason, approved));
        if (!await claims.TrySaveChangesAsync(ct))
            return ClaimErrors.VersionConflict(await claims.GetVersionAsync(claimId, ct));

        LogStatusChanged(logger, claim.Id, from, to);
        return await ReloadDetailAsync(claimId, ct);
    }

    public async Task<ServiceResult<ClaimDetailDto>> AssignAsync(
        CurrentUser user, Guid claimId, uint expectedVersion, AssignRequest request, CancellationToken ct)
    {
        // Role is enforced on the endpoint too; checked here so the rule holds for any caller of the service.
        if (!user.IsSupervisor)
            return new ServiceError(ErrorKind.Forbidden, "Only supervisors can assign claims");

        var loaded = await LoadForChangeAsync(user, claimId, expectedVersion, ct);
        if (!loaded.IsSuccess) return loaded.Error!;
        var claim = loaded.Value!;

        if (claim.Status == ClaimStatus.Closed)
            return ClaimErrors.Closed(claim.ClaimNumber);

        var adjusterId = request.AdjusterId!.Value;
        var adjuster = await adjusters.GetAdjusterAsync(adjusterId, ct);
        if (adjuster is null)
            return ServiceErrors.Validation("adjusterId", "No adjuster exists with this id.");
        if (!adjuster.Markets.Contains(claim.Market))
            return ServiceErrors.Validation("adjusterId", $"{adjuster.FullName} does not cover the {claim.Market} market.");

        if (claim.AssignedAdjusterId == adjusterId)
            return await ReloadDetailAsync(claimId, ct);   // already assigned to them: nothing to do

        var previous = claim.AssignedAdjusterId is { } previousId ? await adjusters.GetUserRefAsync(previousId, ct) : null;
        var now = Now;

        claim.AssignedAdjusterId = adjusterId;
        if (claim.Status == ClaimStatus.New) claim.Status = ClaimStatus.Assigned;   // New → Assigned only happens here

        claims.AddActivity(ActivityFactory.Assigned(claim.Id, user.Id, now, previous, UserRef.From(adjuster)));
        if (!await claims.TrySaveChangesAsync(ct))
            return ClaimErrors.VersionConflict(await claims.GetVersionAsync(claimId, ct));

        LogAssigned(logger, claim.Id, adjusterId);
        return await ReloadDetailAsync(claimId, ct);
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>404 → 403 → 409, in that order, for every change.</summary>
    private async Task<ServiceResult<Claim>> LoadForChangeAsync(CurrentUser user, Guid claimId, uint expectedVersion, CancellationToken ct)
    {
        var claim = await claims.GetForUpdateAsync(claimId, ct);
        if (claim is null) return ClaimErrors.NotFound(claimId);

        var denied = ClaimAccess.Check(user, claim.AssignedAdjusterId, claim.ClaimNumber);
        if (denied is not null) return denied;

        if (claim.Version != expectedVersion) return ClaimErrors.VersionConflict(claim.Version);
        return claim;
    }

    private async Task<ServiceResult<ClaimDetailDto>> ReloadDetailAsync(Guid claimId, CancellationToken ct)
    {
        var data = await claims.GetDetailAsync(claimId, ct)
            ?? throw new InvalidOperationException($"Claim {claimId} disappeared after an update.");
        return await ToDetailAsync(data, ct);
    }

    private async Task<ServiceResult<ClaimDetailDto>> ToDetailAsync(ClaimDetailData data, CancellationToken ct)
    {
        var policy = await GetPolicyAsync(data.Claim.PolicyId, data.Claim.Id, ct);

        // Anyone who passed the access check may perform the lifecycle moves (contract §2), so the
        // state machine's targets are already "filtered for the current user".
        var allowed = ClaimStateMachine.TransitionTargets(data.Claim.Status);
        return ClaimMapper.ToDetail(data, policy, allowed, Now);
    }

    private async Task<Policy> GetPolicyAsync(Guid policyId, Guid claimId, CancellationToken ct) =>
        await policies.GetPolicyAsync(policyId, ct)
        ?? throw new InvalidOperationException($"Policy {policyId} for claim {claimId} is missing.");

    private sealed record ClaimEdit(
        DateOnly LossDate, string LossLocation, string LossDescription, Priority Priority, decimal EstimatedAmount,
        string ClaimantName, ClaimantType ClaimantType, string? ClaimantEmail, string? ClaimantPhone,
        string? VehicleRegistration, string? PropertyAddress);

    /// <summary>Trims text; empty optional fields become null.</summary>
    private static ClaimEdit Normalise(UpdateClaimRequest r) => new(
        r.LossDate!.Value,
        r.LossLocation.Trim(),
        r.LossDescription.Trim(),
        r.Priority!.Value,
        r.EstimatedAmount!.Value,
        r.ClaimantName.Trim(),
        r.ClaimantType!.Value,
        NullIfEmpty(r.ClaimantEmail),
        NullIfEmpty(r.ClaimantPhone),
        NullIfEmpty(r.VehicleRegistration)?.ToUpperInvariant(),
        NullIfEmpty(r.PropertyAddress));

    /// <summary>Rules beyond model binding (CLAUDE.md §5): the right type-specific field, dates, money.</summary>
    private Dictionary<string, string[]> ValidateEdit(Claim claim, ClaimEdit e)
    {
        var errors = new Dictionary<string, string[]>();
        void Add(string field, string message) => errors[field] = [message];

        if (e.LossLocation.Length == 0) Add("lossLocation", "Loss location is required.");
        if (e.LossDescription.Length == 0) Add("lossDescription", "Loss description is required.");
        if (e.ClaimantName.Length == 0) Add("claimantName", "Claimant name is required.");
        if (e.LossDate > DateOnly.FromDateTime(Now)) Add("lossDate", "Loss date cannot be in the future.");
        if (!HasAtMostTwoDecimals(e.EstimatedAmount)) Add("estimatedAmount", "Estimated amount can have at most 2 decimal places.");
        if (e.ClaimantEmail is not null && !EmailFormat.IsValid(e.ClaimantEmail)) Add("claimantEmail", "Claimant email is not a valid email address.");

        if (claim.LossType == LossType.Motor)
        {
            if (e.VehicleRegistration is null) Add("vehicleRegistration", "Vehicle registration is required for motor claims.");
            if (e.PropertyAddress is not null) Add("propertyAddress", "Property address applies to property claims only.");
        }
        else
        {
            if (e.PropertyAddress is null) Add("propertyAddress", "Property address is required for property claims.");
            if (e.VehicleRegistration is not null) Add("vehicleRegistration", "Vehicle registration applies to motor claims only.");
        }
        return errors;
    }

    /// <summary>Applies the edit and returns the camelCase names of the fields that actually changed.</summary>
    private static List<string> ApplyEdit(Claim c, ClaimEdit e)
    {
        var changed = new List<string>();
        void Set<T>(string field, T current, T next, Action<T> assign)
        {
            if (EqualityComparer<T>.Default.Equals(current, next)) return;
            assign(next);
            changed.Add(field);
        }

        Set("lossDate", c.LossDate, e.LossDate, v => c.LossDate = v);
        Set("lossLocation", c.LossLocation, e.LossLocation, v => c.LossLocation = v);
        Set("lossDescription", c.LossDescription, e.LossDescription, v => c.LossDescription = v);
        Set("priority", c.Priority, e.Priority, v => c.Priority = v);
        Set("estimatedAmount", c.EstimatedAmount, e.EstimatedAmount, v => c.EstimatedAmount = v);
        Set("claimantName", c.ClaimantName, e.ClaimantName, v => c.ClaimantName = v);
        Set("claimantType", c.ClaimantType, e.ClaimantType, v => c.ClaimantType = v);
        Set("claimantEmail", c.ClaimantEmail, e.ClaimantEmail, v => c.ClaimantEmail = v);
        Set("claimantPhone", c.ClaimantPhone, e.ClaimantPhone, v => c.ClaimantPhone = v);
        Set("vehicleRegistration", c.VehicleRegistration, e.VehicleRegistration, v => c.VehicleRegistration = v);
        Set("propertyAddress", c.PropertyAddress, e.PropertyAddress, v => c.PropertyAddress = v);
        return changed;
    }

    private static bool HasAtMostTwoDecimals(decimal value) => decimal.Round(value, 2) == value;

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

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

    // Business events: IDs and statuses only, never claimant data (CLAUDE.md §8a).
    [LoggerMessage(Level = LogLevel.Information, Message = "Claim {ClaimId} updated ({ChangedFieldCount} fields)")]
    private static partial void LogClaimUpdated(ILogger logger, Guid claimId, int changedFieldCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Claim {ClaimId} moved {From} -> {To}")]
    private static partial void LogStatusChanged(ILogger logger, Guid claimId, ClaimStatus from, ClaimStatus to);

    [LoggerMessage(Level = LogLevel.Information, Message = "Claim {ClaimId} assigned to adjuster {AdjusterId}")]
    private static partial void LogAssigned(ILogger logger, Guid claimId, Guid adjusterId);
}
