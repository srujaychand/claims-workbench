using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>Data access for repairer messages.</summary>
public interface IMessageRepository
{
    /// <summary>A claim's messages, oldest first (conversation order).</summary>
    Task<IReadOnlyList<MessageRow>> GetForClaimAsync(Guid claimId, CancellationToken ct);

    Task<MessageRow?> GetAsync(Guid messageId, CancellationToken ct);

    /// <summary>Inserts the message and its activity in one transaction.</summary>
    Task AddAsync(RepairerMessage message, ClaimActivity activity, CancellationToken ct);

    /// <summary>Sets <c>readAt</c> on every unread inbound message of the claim. Returns how many changed.</summary>
    Task<int> MarkInboundReadAsync(Guid claimId, DateTime readAt, CancellationToken ct);
}
