using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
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

/// <summary>
/// Claim detail: a superset of <see cref="ClaimListItemDto"/>. System.Text.Json writes a derived type's own
/// properties first, so these carry order 1 to appear after the list fields (contract §4 order).
/// </summary>
public sealed class ClaimDetailDto : ClaimListItemDto
{
    [JsonPropertyOrder(1)] public DateOnly LossDate { get; set; }
    [JsonPropertyOrder(1)] public string LossLocation { get; set; } = "";
    [JsonPropertyOrder(1)] public string LossDescription { get; set; } = "";
    [JsonPropertyOrder(1)] public ClaimantType ClaimantType { get; set; }
    [JsonPropertyOrder(1)] public string? ClaimantEmail { get; set; }
    [JsonPropertyOrder(1)] public string? ClaimantPhone { get; set; }
    [JsonPropertyOrder(1)] public string? VehicleRegistration { get; set; }
    [JsonPropertyOrder(1)] public string? PropertyAddress { get; set; }
    [JsonPropertyOrder(1)] public DateTime? ClosedAt { get; set; }
    [JsonPropertyOrder(1)] public PolicySnapshotDto Policy { get; set; } = null!;
    [JsonPropertyOrder(1)] public IReadOnlyList<ClaimStatus> AllowedTransitions { get; set; } = [];
    [JsonPropertyOrder(1)] public uint Version { get; set; }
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

/// <summary>
/// <c>PUT /claims/{id}</c>: the full editable set (full replacement). Status, assignee, approved amount,
/// policy, market, loss type and claim number are deliberately absent: they can't be changed here.
/// </summary>
public sealed class UpdateClaimRequest
{
    [Required]
    public DateOnly? LossDate { get; init; }

    [Required, MaxLength(300)]
    public string LossLocation { get; init; } = "";

    [Required, MaxLength(4000)]
    public string LossDescription { get; init; } = "";

    [Required]
    public Priority? Priority { get; init; }

    /// <summary>In the claim's currency; at most 2 decimal places.</summary>
    [Required, Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal? EstimatedAmount { get; init; }

    [Required, MaxLength(200)]
    public string ClaimantName { get; init; } = "";

    [Required]
    public ClaimantType? ClaimantType { get; init; }

    /// <summary>Optional; empty means none. Format checked by the service after trimming.</summary>
    [MaxLength(254)]
    public string? ClaimantEmail { get; init; }

    [MaxLength(40)]
    public string? ClaimantPhone { get; init; }

    /// <summary>Required for motor claims; must be empty for property claims.</summary>
    [MaxLength(20)]
    public string? VehicleRegistration { get; init; }

    /// <summary>Required for property claims; must be empty for motor claims.</summary>
    [MaxLength(300)]
    public string? PropertyAddress { get; init; }
}

/// <summary><c>POST /claims/{id}/transitions</c>.</summary>
public sealed class TransitionRequest
{
    [Required]
    public ClaimStatus? ToStatus { get; init; }

    /// <summary>Required for → Approved only; &gt; 0 and ≤ the policy coverage limit.</summary>
    public decimal? ApprovedAmount { get; init; }

    /// <summary>Required for → AwaitingInfo and → Declined; max 1000 characters.</summary>
    public string? Reason { get; init; }
}

/// <summary><c>POST /claims/{id}/assign</c> (Supervisor only).</summary>
public sealed class AssignRequest
{
    [Required]
    public Guid? AdjusterId { get; init; }
}
