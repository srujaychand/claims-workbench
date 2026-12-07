using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Dtos;

/// <summary>A partner repairer (contract §5.6).</summary>
public sealed record RepairerDto(Guid Id, string Name, Market Market, string Email, string Phone);

/// <summary>An adjuster for the supervisor's reassign dropdown (contract §5.6).</summary>
public sealed record AdjusterDto(Guid Id, string Name, string Email, IReadOnlyList<Market> Markets, int OpenClaimCount);
