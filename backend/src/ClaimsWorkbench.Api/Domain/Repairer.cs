namespace ClaimsWorkbench.Api.Domain;

public class Repairer
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public Market Market { get; set; }
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
}

/// <summary>A message to or from a partner repairer. Outbound messages are delivered synchronously.</summary>
public class RepairerMessage
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public Guid RepairerId { get; set; }
    public Repairer Repairer { get; set; } = null!;
    public MessageDirection Direction { get; set; }
    public string Body { get; set; } = "";

    /// <summary>Null for inbound messages.</summary>
    public Guid? SentById { get; set; }
    public AppUser? SentBy { get; set; }

    public DateTimeOffset SentAt { get; set; }
    public MessageStatus Status { get; set; }

    /// <summary>Only meaningful for inbound messages; null = unread.</summary>
    public DateTimeOffset? ReadAt { get; set; }
}
