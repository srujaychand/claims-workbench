namespace ClaimsWorkbench.Api.Domain;

/// <summary>
/// A motor or property claim (single table, CLAUDE.md §5). Concurrency token is PostgreSQL <c>xmin</c>.
/// Do not add "last activity" or counters here: child inserts would change xmin and cause false 409s (§6).
/// SLA-overdue and policy-coverage flags are computed at query time, never stored.
/// </summary>
public class Claim
{
    public Guid Id { get; set; }
    public string ClaimNumber { get; set; } = "";

    public Guid PolicyId { get; set; }
    public Policy Policy { get; set; } = null!;

    public Market Market { get; set; }
    public LossType LossType { get; set; }
    public ClaimStatus Status { get; set; }
    public Priority Priority { get; set; }

    public Guid? AssignedAdjusterId { get; set; }
    public AppUser? AssignedAdjuster { get; set; }

    // Claimant
    public string ClaimantName { get; set; } = "";
    public ClaimantType ClaimantType { get; set; }
    public string? ClaimantEmail { get; set; }
    public string? ClaimantPhone { get; set; }

    // Loss details
    public DateOnly LossDate { get; set; }
    public string LossLocation { get; set; } = "";
    public string LossDescription { get; set; } = "";
    public string? VehicleRegistration { get; set; }   // required when Motor
    public string? PropertyAddress { get; set; }       // required when Property

    // Money: amounts in Currency (the market's currency; never changes)
    public string Currency { get; set; } = "";
    public decimal EstimatedAmount { get; set; }
    public decimal? ApprovedAmount { get; set; }       // set only by the → Approved transition

    public DateTimeOffset ReportedAt { get; set; }
    public DateTimeOffset SlaDueDate { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }

    /// <summary>Mapped to PostgreSQL xmin; exposed as <c>version</c> and the ETag.</summary>
    public uint Version { get; set; }

    public List<ClaimActivity> Activities { get; set; } = [];
    public List<ClaimDocument> Documents { get; set; } = [];
    public List<RepairerMessage> Messages { get; set; } = [];
}
