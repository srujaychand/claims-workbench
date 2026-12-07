namespace ClaimsWorkbench.Api.Domain;

/// <summary>
/// The claim status lifecycle: the single source of truth (CLAUDE.md §5). Pure and side-effect free.
/// Who may perform a transition (adjuster on own claim, supervisor) is decided by the claim service,
/// which filters <see cref="TransitionTargets"/> into the API's <c>allowedTransitions</c>.
/// </summary>
public static class ClaimStateMachine
{
    public const int MaxReasonLength = 1000;

    /// <summary>The full lifecycle, as in CLAUDE.md §5 and docs/api-contract.md §3.</summary>
    private static readonly Dictionary<ClaimStatus, ClaimStatus[]> Lifecycle = new()
    {
        [ClaimStatus.New] = [ClaimStatus.Assigned],
        [ClaimStatus.Assigned] = [ClaimStatus.UnderReview],
        [ClaimStatus.UnderReview] = [ClaimStatus.AwaitingInfo, ClaimStatus.Approved, ClaimStatus.Declined],
        [ClaimStatus.AwaitingInfo] = [ClaimStatus.UnderReview],
        [ClaimStatus.Approved] = [ClaimStatus.Settled],
        [ClaimStatus.Declined] = [ClaimStatus.Closed],
        [ClaimStatus.Settled] = [ClaimStatus.Closed],
        [ClaimStatus.Closed] = [],   // reopening is out of scope
    };

    /// <summary>True if the lifecycle allows <paramref name="from"/> → <paramref name="to"/> by any route.</summary>
    public static bool IsInLifecycle(ClaimStatus from, ClaimStatus to) => Lifecycle[from].Contains(to);

    /// <summary>
    /// Statuses reachable through <c>POST /claims/{id}/transitions</c>. <c>New → Assigned</c> is excluded:
    /// it happens only through the assign endpoint.
    /// </summary>
    public static IReadOnlyList<ClaimStatus> TransitionTargets(ClaimStatus from) =>
        Lifecycle[from].Where(to => !(from == ClaimStatus.New && to == ClaimStatus.Assigned)).ToArray();

    public static bool RequiresReason(ClaimStatus to) => to is ClaimStatus.AwaitingInfo or ClaimStatus.Declined;

    public static bool RequiresApprovedAmount(ClaimStatus to) => to == ClaimStatus.Approved;

    /// <summary>
    /// Validates a transition request. An invalid move is reported first (→ 422); otherwise field rules are
    /// checked (→ 400): reason required for AwaitingInfo/Declined, max length; approvedAmount required for
    /// Approved only, &gt; 0 and ≤ the policy coverage limit.
    /// </summary>
    public static TransitionValidation Validate(
        ClaimStatus from, ClaimStatus to, string? reason, decimal? approvedAmount, decimal coverageLimit)
    {
        var targets = TransitionTargets(from);
        if (!targets.Contains(to))
            return new TransitionValidation.InvalidTransition(from, to, targets);

        var errors = new Dictionary<string, string[]>();

        if (RequiresReason(to) && string.IsNullOrWhiteSpace(reason))
            errors["reason"] = [$"A reason is required to move a claim to {to}."];
        else if (reason is { Length: > MaxReasonLength })
            errors["reason"] = [$"Reason must be at most {MaxReasonLength} characters."];

        if (RequiresApprovedAmount(to))
        {
            if (approvedAmount is null)
                errors["approvedAmount"] = ["An approved amount is required to approve a claim."];
            else if (approvedAmount <= 0)
                errors["approvedAmount"] = ["Approved amount must be greater than zero."];
            else if (approvedAmount > coverageLimit)
                errors["approvedAmount"] = ["Approved amount cannot exceed the policy coverage limit."];
        }
        else if (approvedAmount is not null)
        {
            errors["approvedAmount"] = ["Approved amount can only be set when approving a claim."];
        }

        return errors.Count == 0
            ? TransitionValidation.Valid.Instance
            : new TransitionValidation.Invalid(errors);
    }
}

/// <summary>Outcome of <see cref="ClaimStateMachine.Validate"/>.</summary>
public abstract record TransitionValidation
{
    private TransitionValidation() { }

    public sealed record Valid : TransitionValidation
    {
        public static readonly Valid Instance = new();
    }

    /// <summary>The move is not allowed from the current status (→ 422 with <c>allowedTransitions</c>).</summary>
    public sealed record InvalidTransition(ClaimStatus From, ClaimStatus To, IReadOnlyList<ClaimStatus> Allowed) : TransitionValidation
    {
        public string Detail => $"Cannot move claim from '{From}' to '{To}'.";
    }

    /// <summary>The move is allowed but the request fields break a rule (→ 400, keyed by camelCase field).</summary>
    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : TransitionValidation;
}
