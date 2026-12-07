using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Features.Claims;

namespace ClaimsWorkbench.Tests.Auth;

public class ClaimAccessTests
{
    private const string ClaimNumber = "CLM-UK-2026-000317";
    private static readonly Guid Priya = Guid.NewGuid();
    private static readonly Guid Liam = Guid.NewGuid();
    private static readonly CurrentUser AdjusterPriya = new(Priya, Roles.Adjuster);
    private static readonly CurrentUser Supervisor = new(Guid.NewGuid(), Roles.Supervisor);

    [Fact]
    public void Adjuster_can_access_own_claim() =>
        Assert.Null(ClaimAccess.Check(AdjusterPriya, Priya, ClaimNumber));

    [Fact]
    public void Adjuster_gets_403_with_clear_message_for_another_adjusters_claim()
    {
        var error = ClaimAccess.Check(AdjusterPriya, Liam, ClaimNumber);

        Assert.NotNull(error);
        Assert.Equal(ErrorKind.Forbidden, error.Kind);
        Assert.Equal("Claim not assigned to you", error.Title);
        Assert.Equal("Claim CLM-UK-2026-000317 is assigned to another adjuster.", error.Detail);
    }

    [Fact]
    public void Adjuster_gets_403_for_an_unassigned_claim()
    {
        var error = ClaimAccess.Check(AdjusterPriya, assignedAdjusterId: null, ClaimNumber);

        Assert.Equal(ErrorKind.Forbidden, error?.Kind);
        Assert.Equal("Claim CLM-UK-2026-000317 is not assigned to you.", error?.Detail);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Supervisor_can_access_any_claim(bool assigned) =>
        Assert.Null(ClaimAccess.Check(Supervisor, assigned ? Liam : null, ClaimNumber));

    [Fact]
    public void Caseload_is_scoped_to_the_adjuster_and_unrestricted_for_a_supervisor()
    {
        Assert.Equal(Priya, ClaimAccess.CaseloadScope(AdjusterPriya));
        Assert.Null(ClaimAccess.CaseloadScope(Supervisor));
    }

    [Fact]
    public void Not_found_is_a_404_error() =>
        Assert.Equal(ErrorKind.NotFound, ClaimErrors.NotFound(Guid.NewGuid()).Kind);
}
