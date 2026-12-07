using ClaimsWorkbench.Api.Services;

namespace ClaimsWorkbench.Api.Infrastructure.Repairers;

/// <summary>
/// Stand-in for the partner integration: accepts every message immediately. Logs IDs only, never the
/// message body (CLAUDE.md §8a). Repairer replies exist only in the seed data (no inbound simulation in v1).
/// </summary>
public sealed partial class FakeRepairerGateway(ILogger<FakeRepairerGateway> logger) : IRepairerGateway
{
    public Task SendAsync(OutboundRepairerMessage message, CancellationToken ct)
    {
        LogDelivered(logger, message.MessageId, message.RepairerId);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Fake gateway delivered message {MessageId} to repairer {RepairerId}")]
    private static partial void LogDelivered(ILogger logger, Guid messageId, Guid repairerId);
}
