using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;

namespace ClaimsWorkbench.Api.Features.Claims;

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
}
