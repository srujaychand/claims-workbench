using ClaimsWorkbench.Api.Domain;
using static ClaimsWorkbench.Api.Domain.ClaimStatus;

namespace ClaimsWorkbench.Tests.Domain;

/// <summary>
/// CLAUDE.md §12: every allowed and every rejected transition, plus the reason and approved-amount rules.
/// The expected table is written out here independently of the implementation, copied from CLAUDE.md §5.
/// </summary>
public class ClaimStateMachineTests
{
    private const decimal CoverageLimit = 50_000m;

    /// <summary>Statuses reachable through the transitions endpoint (New → Assigned is assign-endpoint only).</summary>
    private static readonly Dictionary<ClaimStatus, ClaimStatus[]> ExpectedTargets = new()
    {
        [New] = [],
        [Assigned] = [UnderReview],
        [UnderReview] = [AwaitingInfo, Approved, Declined],
        [AwaitingInfo] = [UnderReview],
        [Approved] = [Settled],
        [Declined] = [Closed],
        [Settled] = [Closed],
        [Closed] = [],
    };

    public static TheoryData<ClaimStatus, ClaimStatus> AllowedPairs()
    {
        var data = new TheoryData<ClaimStatus, ClaimStatus>();
        foreach (var (from, targets) in ExpectedTargets)
            foreach (var to in targets)
                data.Add(from, to);
        return data;
    }

    public static TheoryData<ClaimStatus, ClaimStatus> RejectedPairs()
    {
        var data = new TheoryData<ClaimStatus, ClaimStatus>();
        foreach (var from in Enum.GetValues<ClaimStatus>())
            foreach (var to in Enum.GetValues<ClaimStatus>())
                if (!ExpectedTargets[from].Contains(to))
                    data.Add(from, to);
        return data;
    }

    /// <summary>Builds a request that satisfies the field rules for <paramref name="to"/>.</summary>
    private static TransitionValidation ValidateWellFormed(ClaimStatus from, ClaimStatus to) =>
        ClaimStateMachine.Validate(
            from, to,
            reason: ClaimStateMachine.RequiresReason(to) ? "Because." : null,
            approvedAmount: to == Approved ? 1_000m : null,
            coverageLimit: CoverageLimit);

    // ------------------------------------------------------------------ table

    [Fact]
    public void Expected_table_covers_every_status() =>
        Assert.Equal(Enum.GetValues<ClaimStatus>().Order(), ExpectedTargets.Keys.Order());

    [Theory]
    [InlineData(New)]
    [InlineData(Assigned)]
    [InlineData(UnderReview)]
    [InlineData(AwaitingInfo)]
    [InlineData(Approved)]
    [InlineData(Declined)]
    [InlineData(Settled)]
    [InlineData(Closed)]
    public void TransitionTargets_match_the_lifecycle_table(ClaimStatus from) =>
        Assert.Equal(ExpectedTargets[from].Order(), ClaimStateMachine.TransitionTargets(from).Order());

    [Theory]
    [MemberData(nameof(AllowedPairs))]
    public void Allowed_transition_is_valid(ClaimStatus from, ClaimStatus to) =>
        Assert.IsType<TransitionValidation.Valid>(ValidateWellFormed(from, to));

    [Theory]
    [MemberData(nameof(RejectedPairs))]
    public void Rejected_transition_is_invalid_with_allowed_list(ClaimStatus from, ClaimStatus to)
    {
        var result = Assert.IsType<TransitionValidation.InvalidTransition>(ValidateWellFormed(from, to));

        Assert.Equal(from, result.From);
        Assert.Equal(to, result.To);
        Assert.Equal(ExpectedTargets[from].Order(), result.Allowed.Order());
        Assert.Equal($"Cannot move claim from '{from}' to '{to}'.", result.Detail);
    }

    [Fact]
    public void New_to_Assigned_is_in_the_lifecycle_but_only_via_the_assign_endpoint()
    {
        Assert.True(ClaimStateMachine.IsInLifecycle(New, Assigned));
        Assert.Empty(ClaimStateMachine.TransitionTargets(New));
        Assert.IsType<TransitionValidation.InvalidTransition>(ValidateWellFormed(New, Assigned));
    }

    [Fact]
    public void Closed_has_no_way_out() =>
        Assert.All(Enum.GetValues<ClaimStatus>(), to => Assert.False(ClaimStateMachine.IsInLifecycle(Closed, to)));

    [Fact]
    public void Invalid_transition_is_reported_before_field_errors()
    {
        // Settled is not reachable from UnderReview; the bad amount must not turn this into a 400.
        var result = ClaimStateMachine.Validate(UnderReview, Settled, reason: null, approvedAmount: -5m, CoverageLimit);
        Assert.IsType<TransitionValidation.InvalidTransition>(result);
    }

    // ------------------------------------------------------------------ reason

    [Theory]
    [InlineData(UnderReview, AwaitingInfo, null)]
    [InlineData(UnderReview, AwaitingInfo, "")]
    [InlineData(UnderReview, AwaitingInfo, "   ")]
    [InlineData(UnderReview, Declined, null)]
    [InlineData(UnderReview, Declined, "")]
    [InlineData(UnderReview, Declined, "   ")]
    public void Reason_is_required_for_AwaitingInfo_and_Declined(ClaimStatus from, ClaimStatus to, string? reason)
    {
        var result = Assert.IsType<TransitionValidation.Invalid>(
            ClaimStateMachine.Validate(from, to, reason, approvedAmount: null, CoverageLimit));

        Assert.Equal(["reason"], result.Errors.Keys);
    }

    [Theory]
    [InlineData(Assigned, UnderReview)]
    [InlineData(AwaitingInfo, UnderReview)]
    [InlineData(Approved, Settled)]
    [InlineData(Declined, Closed)]
    [InlineData(Settled, Closed)]
    public void Reason_is_optional_for_other_transitions(ClaimStatus from, ClaimStatus to)
    {
        Assert.False(ClaimStateMachine.RequiresReason(to));
        Assert.IsType<TransitionValidation.Valid>(ClaimStateMachine.Validate(from, to, null, null, CoverageLimit));
        Assert.IsType<TransitionValidation.Valid>(ClaimStateMachine.Validate(from, to, "Optional note.", null, CoverageLimit));
    }

    [Fact]
    public void Reason_is_optional_when_approving() =>
        Assert.IsType<TransitionValidation.Valid>(ClaimStateMachine.Validate(UnderReview, Approved, null, 100m, CoverageLimit));

    [Fact]
    public void Reason_at_max_length_is_accepted() =>
        Assert.IsType<TransitionValidation.Valid>(ClaimStateMachine.Validate(
            UnderReview, Declined, new string('x', ClaimStateMachine.MaxReasonLength), null, CoverageLimit));

    [Fact]
    public void Reason_over_max_length_is_rejected()
    {
        var result = Assert.IsType<TransitionValidation.Invalid>(ClaimStateMachine.Validate(
            UnderReview, Declined, new string('x', ClaimStateMachine.MaxReasonLength + 1), null, CoverageLimit));
        Assert.Equal(["reason"], result.Errors.Keys);
    }

    // ------------------------------------------------------------------ approved amount

    // Decimal data (not InlineData doubles): money is never a float, in tests either.
    public static TheoryData<decimal?> RejectedApprovedAmounts() =>
        new() { null, 0m, -0.01m, -100m, CoverageLimit + 0.01m, 1_000_000m };

    public static TheoryData<decimal> AcceptedApprovedAmounts() =>
        new() { 0.01m, 3_850m, CoverageLimit /* exactly the limit */ };

    [Theory]
    [MemberData(nameof(RejectedApprovedAmounts))]
    public void Approving_requires_an_amount_greater_than_zero_and_within_coverage(decimal? amount)
    {
        var result = Assert.IsType<TransitionValidation.Invalid>(ClaimStateMachine.Validate(
            UnderReview, Approved, reason: null, approvedAmount: amount, CoverageLimit));

        Assert.Equal(["approvedAmount"], result.Errors.Keys);
    }

    [Theory]
    [MemberData(nameof(AcceptedApprovedAmounts))]
    public void Approving_accepts_an_amount_within_coverage(decimal amount) =>
        Assert.IsType<TransitionValidation.Valid>(ClaimStateMachine.Validate(
            UnderReview, Approved, reason: null, approvedAmount: amount, CoverageLimit));

    [Theory]
    [InlineData(Assigned, UnderReview)]
    [InlineData(UnderReview, AwaitingInfo)]
    [InlineData(UnderReview, Declined)]
    [InlineData(AwaitingInfo, UnderReview)]
    [InlineData(Approved, Settled)]
    [InlineData(Declined, Closed)]
    [InlineData(Settled, Closed)]
    public void Approved_amount_is_only_allowed_when_approving(ClaimStatus from, ClaimStatus to)
    {
        var result = Assert.IsType<TransitionValidation.Invalid>(ClaimStateMachine.Validate(
            from, to, reason: "Because.", approvedAmount: 100m, CoverageLimit));

        Assert.Equal(["approvedAmount"], result.Errors.Keys);
    }

    [Fact]
    public void Multiple_field_errors_are_reported_together()
    {
        var result = Assert.IsType<TransitionValidation.Invalid>(ClaimStateMachine.Validate(
            UnderReview, Declined, reason: null, approvedAmount: 100m, CoverageLimit));

        Assert.Equal(["approvedAmount", "reason"], result.Errors.Keys.Order());
    }
}
