namespace ClaimsWorkbench.Api.Domain;

/// <summary>
/// The business audit record and timeline entry. Append-only: never updated or deleted (CLAUDE.md §5).
/// <see cref="DataJson"/> holds the type-specific payload described in docs/api-contract.md §5.3.
/// Naming follows the project-wide "who/when" pattern: CreatedBy/CreatedAt, UploadedBy/UploadedAt, SentBy/SentAt.
/// </summary>
public class ClaimActivity
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public ActivityType Type { get; set; }

    /// <summary>The user who performed the action. Null for system or inbound-repairer events.</summary>
    public Guid? CreatedById { get; set; }
    public AppUser? CreatedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string Summary { get; set; } = "";
    public string DataJson { get; set; } = "{}";
}
