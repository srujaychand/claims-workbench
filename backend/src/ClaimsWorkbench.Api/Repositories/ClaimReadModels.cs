using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>
/// Which claims a query may see. Built by the service from <c>ClaimAccess.CaseloadScope</c> and the
/// supervisor's <c>assignedTo</c> filter; the repository applies it but never decides it.
/// </summary>
public sealed record ClaimScope(Guid? RestrictToAdjusterId, Guid? AssignedToAdjusterId = null, bool UnassignedOnly = false);

public enum ClaimSortField { SlaDueDate, Priority, ReportedAt, ClaimNumber, EstimatedAmount }

public sealed record CaseloadFilter(
    ClaimScope Scope,
    IReadOnlyCollection<ClaimStatus> Statuses,
    IReadOnlyCollection<Market> Markets,
    LossType? LossType,
    IReadOnlyCollection<Priority> Priorities,
    bool? SlaOverdue,
    string? Search,
    ClaimSortField Sort,
    bool Descending,
    int Page,
    int PageSize,
    DateTime Now);

/// <summary>Flat read model for one caseload row, projected in SQL.</summary>
public sealed record ClaimListRow(
    Guid Id,
    string ClaimNumber,
    string ClaimantName,
    LossType LossType,
    Market Market,
    ClaimStatus Status,
    Priority Priority,
    Guid? AssignedAdjusterId,
    string? AssignedAdjusterName,
    DateTime ReportedAt,
    DateTime SlaDueDate,
    DateTime? ClosedAt,
    string Currency,
    decimal EstimatedAmount,
    decimal? ApprovedAmount,
    int UnreadMessageCount,
    DateTime LastActivityAt);

public sealed record ClaimSummaryRow(ClaimStatus Status, DateTime SlaDueDate, int UnreadMessageCount);

/// <summary>A claim (with its assigned adjuster) plus the values computed from child tables.</summary>
public sealed record ClaimDetailData(Claim Claim, int UnreadMessageCount, DateTime LastActivityAt);

/// <summary>What a child endpoint (notes, documents, messages) needs to authorise and validate its work.</summary>
public sealed record ClaimAccessRow(Guid Id, string ClaimNumber, Guid? AssignedAdjusterId, ClaimStatus Status, Market Market);

/// <summary>A timeline entry with the actor's display name (null actor = system or repairer).</summary>
public sealed record ActivityRow(
    Guid Id, ActivityType Type, Guid? CreatedById, string? CreatedByName, DateTime CreatedAt, string Summary, string DataJson);

/// <summary>Document metadata with the uploader's display name. <see cref="StoredName"/> never leaves the API.</summary>
public sealed record DocumentRow(
    Guid Id, string FileName, string StoredName, string ContentType, long SizeBytes, DocumentCategory Category,
    Guid UploadedById, string UploadedByName, DateTime UploadedAt);

/// <summary>A repairer message with the repairer's and sender's display names.</summary>
public sealed record MessageRow(
    Guid Id, Guid RepairerId, string RepairerName, MessageDirection Direction, string Body,
    Guid? SentById, string? SentByName, DateTime SentAt, MessageStatus Status, DateTime? ReadAt);

/// <summary>An adjuster with the number of their claims that aren't Closed.</summary>
public sealed record AdjusterRow(Guid Id, string FullName, string Email, IReadOnlyList<Market> Markets, int OpenClaimCount);
