using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Repositories;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Resource-based authorisation for claims (CLAUDE.md §8), enforced in the service layer:
/// a Supervisor can see and change every claim; an Adjuster only claims assigned to them.
/// Pure functions, so they work on a loaded claim or on projected fields.
/// </summary>
public static class ClaimAccess
{
    /// <summary>Null when allowed; otherwise the 403 error to return.</summary>
    public static ServiceError? Check(CurrentUser user, Guid? assignedAdjusterId, string claimNumber)
    {
        if (user.IsSupervisor) return null;
        if (user.IsAdjuster && assignedAdjusterId == user.Id) return null;

        return assignedAdjusterId is null
            ? ClaimErrors.NotAssignedToYou(claimNumber)
            : ClaimErrors.AssignedToAnotherAdjuster(claimNumber);
    }

    /// <summary>
    /// The adjuster a caseload query must be restricted to: the caller for an Adjuster, null (no restriction)
    /// for a Supervisor. Passed to repositories so they never decide visibility themselves.
    /// </summary>
    public static Guid? CaseloadScope(CurrentUser user) => user.IsSupervisor ? null : user.Id;

    /// <summary>
    /// For endpoints on a claim's children: 404 if the claim doesn't exist, 403 if the user may not work on
    /// it, otherwise the claim's access row. Same order and wording as the claim endpoints.
    /// </summary>
    public static async Task<ServiceResult<ClaimAccessRow>> LoadAccessibleAsync(
        this IClaimRepository claims, CurrentUser user, Guid claimId, CancellationToken ct)
    {
        var claim = await claims.GetAccessRowAsync(claimId, ct);
        if (claim is null) return ClaimErrors.NotFound(claimId);
        return Check(user, claim.AssignedAdjusterId, claim.ClaimNumber) is { } denied ? denied : claim;
    }
}

/// <summary>Claim errors with the titles and wording from docs/api-contract.md §1.</summary>
public static class ClaimErrors
{
    private const string ForbiddenTitle = "Claim not assigned to you";

    public static ServiceError NotFound(Guid claimId) =>
        new(ErrorKind.NotFound, "Claim not found", $"No claim exists with id {claimId}.");

    public static ServiceError AssignedToAnotherAdjuster(string claimNumber) =>
        new(ErrorKind.Forbidden, ForbiddenTitle, $"Claim {claimNumber} is assigned to another adjuster.");

    public static ServiceError NotAssignedToYou(string claimNumber) =>
        new(ErrorKind.Forbidden, ForbiddenTitle, $"Claim {claimNumber} is not assigned to you.");

    public static ServiceError VersionConflict(uint? currentVersion) =>
        new(ErrorKind.Conflict, "Claim was modified by another user", "Reload the claim and try again.",
            Extensions: new Dictionary<string, object?> { ["currentVersion"] = currentVersion });

    public static ServiceError NotEditable(string claimNumber, ClaimStatus status) =>
        new(ErrorKind.BusinessRule, "Claim cannot be edited", $"Claim {claimNumber} is {status}; its details can no longer be edited.");

    public static ServiceError Closed(string claimNumber) =>
        new(ErrorKind.BusinessRule, "Claim is closed", $"Claim {claimNumber} is closed and cannot be changed.");

    public static ServiceError InvalidTransition(TransitionValidation.InvalidTransition invalid) =>
        new(ErrorKind.BusinessRule, "Invalid status transition", invalid.Detail,
            Extensions: new Dictionary<string, object?> { ["allowedTransitions"] = invalid.Allowed });
}
