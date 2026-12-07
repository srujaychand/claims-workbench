using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using ClaimsWorkbench.Api.Common.Paging;
using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Dtos;

// Response shapes match docs/api-contract.md §4. Request DTOs are classes with init-only properties so
// validation error keys use the camelCase JSON names.

public sealed record MoneyDto(decimal Amount, string Currency);

/// <summary>One row of the caseload.</summary>
public class ClaimListItemDto
{
    public Guid Id { get; set; }
    public string ClaimNumber { get; set; } = "";
    public string ClaimantName { get; set; } = "";
    public LossType LossType { get; set; }
    public Market Market { get; set; }
    public ClaimStatus Status { get; set; }
    public Priority Priority { get; set; }
    public UserRef? AssignedAdjuster { get; set; }
    public DateTime ReportedAt { get; set; }
    public DateTime SlaDueDate { get; set; }
    public bool IsSlaOverdue { get; set; }
    public int DaysOpen { get; set; }
    public MoneyDto EstimatedAmount { get; set; } = null!;
    public MoneyDto? ApprovedAmount { get; set; }
    public int UnreadMessageCount { get; set; }
    public DateTime LastActivityAt { get; set; }
}

public sealed record PolicySnapshotDto(
    Guid Id,
    string PolicyNumber,
    string HolderName,
    string Product,
    DateOnly InceptionDate,
    DateOnly ExpiryDate,
    MoneyDto Excess,
    MoneyDto CoverageLimit,
    bool IsLossDateCovered);

/// <summary>Claim detail: a superset of <see cref="ClaimListItemDto"/>.</summary>
public sealed class ClaimDetailDto : ClaimListItemDto
{
    public DateOnly LossDate { get; set; }
    public string LossLocation { get; set; } = "";
    public string LossDescription { get; set; } = "";
    public ClaimantType ClaimantType { get; set; }
    public string? ClaimantEmail { get; set; }
    public string? ClaimantPhone { get; set; }
    public string? VehicleRegistration { get; set; }
    public string? PropertyAddress { get; set; }
    public DateTime? ClosedAt { get; set; }
    public PolicySnapshotDto Policy { get; set; } = null!;
    public IReadOnlyList<ClaimStatus> AllowedTransitions { get; set; } = [];
    public uint Version { get; set; }
}

public sealed record ClaimSummaryDto(
    int Open, int SlaOverdue, int DueIn48h, int AwaitingMe, int AwaitingOthers, int UnreadMessages);

/// <summary>Query string for <c>GET /claims</c>.</summary>
public sealed class CaseloadQuery
{
    [FromQuery(Name = "status")]
    public ClaimStatus[]? Status { get; init; }
    [FromQuery(Name = "market")]
    public Market[]? Market { get; init; }
    [FromQuery(Name = "lossType")]
    public LossType? LossType { get; init; }
    [FromQuery(Name = "priority")]
    public Priority[]? Priority { get; init; }
    [FromQuery(Name = "slaOverdue")]
    public bool? SlaOverdue { get; init; }

    /// <summary>Supervisor only: an adjuster ID or <c>unassigned</c>. Ignored for adjusters.</summary>
    [FromQuery(Name = "assignedTo")]
    public string? AssignedTo { get; init; }

    [MaxLength(100)]
    [FromQuery(Name = "search")]
    public string? Search { get; init; }

    /// <summary><c>slaDueDate</c> (default), <c>priority</c>, <c>reportedAt</c>, <c>claimNumber</c>, <c>estimatedAmount</c>; prefix <c>-</c> for descending.</summary>
    [FromQuery(Name = "sort")]
    public string? Sort { get; init; }

    [Range(1, int.MaxValue)]
    [FromQuery(Name = "page")]
    public int Page { get; init; } = 1;

    [Range(1, Paging.MaxPageSize)]
    [FromQuery(Name = "pageSize")]
    public int PageSize { get; init; } = Paging.DefaultPageSize;
}
