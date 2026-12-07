namespace ClaimsWorkbench.Api.Domain;

/// <summary>
/// Claim flags computed at query time, never stored (CLAUDE.md §5). The caseload repository applies the same
/// SLA-overdue definition in SQL when filtering; keep the two in step.
/// </summary>
public static class ClaimRules
{
    /// <summary>Not closed and past its SLA due date.</summary>
    public static bool IsSlaOverdue(ClaimStatus status, DateTime slaDueDate, DateTime now) =>
        status != ClaimStatus.Closed && slaDueDate < now;

    /// <summary>Open and due within the next 48 hours (summary chip).</summary>
    public static bool IsDueWithin48Hours(ClaimStatus status, DateTime slaDueDate, DateTime now) =>
        status != ClaimStatus.Closed && slaDueDate >= now && slaDueDate <= now.AddHours(48);

    /// <summary>Whole days from report to now, or to closure for a closed claim.</summary>
    public static int DaysOpen(DateTime reportedAt, DateTime? closedAt, DateTime now) =>
        Math.Max(0, (int)((closedAt ?? now) - reportedAt).TotalDays);

    /// <summary>"Ball in my court": statuses where the adjuster must act next.</summary>
    public static bool IsAwaitingAdjuster(ClaimStatus status) =>
        status is ClaimStatus.Assigned or ClaimStatus.UnderReview or ClaimStatus.Approved;

    /// <summary>Claim details can be edited until the claim is settled or closed.</summary>
    public static bool IsEditable(ClaimStatus status) => status is not (ClaimStatus.Settled or ClaimStatus.Closed);
}
