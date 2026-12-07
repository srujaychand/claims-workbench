namespace ClaimsWorkbench.Api.Services;

/// <summary>An outbound message as handed to the partner. IDs and the body only.</summary>
public sealed record OutboundRepairerMessage(Guid MessageId, string ClaimNumber, Guid RepairerId, string Body);

/// <summary>
/// Outside system: delivery to partner repairers (CLAUDE.md §4). Synchronous in v1: when this returns, the
/// message counts as <c>Sent</c>. The fake adapter is <c>Infrastructure/Repairers/FakeRepairerGateway</c>;
/// a real integration with retries and an outbox is out of scope (docs/FUTURE.md).
/// </summary>
public interface IRepairerGateway
{
    /// <summary>Delivers the message; throws if the partner can't be reached.</summary>
    Task SendAsync(OutboundRepairerMessage message, CancellationToken ct);
}
