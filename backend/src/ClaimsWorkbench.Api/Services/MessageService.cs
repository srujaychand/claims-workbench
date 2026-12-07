using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Mappers;
using ClaimsWorkbench.Api.Repositories;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Repairer messaging. Outbound messages are delivered synchronously and saved as <c>Sent</c> (CLAUDE.md §2).
/// The repairer must work in the claim's market. Messages are child rows: they never change the claim row.
/// </summary>
public sealed partial class MessageService(
    IClaimRepository claims,
    IMessageRepository messages,
    IRepairerRepository repairers,
    IRepairerGateway gateway,
    TimeProvider clock,
    ILogger<MessageService> logger) : IMessageService
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<ServiceResult<IReadOnlyList<MessageDto>>> GetMessagesAsync(CurrentUser user, Guid claimId, CancellationToken ct)
    {
        var claim = await claims.LoadAccessibleAsync(user, claimId, ct);
        if (!claim.IsSuccess) return claim.Error!;

        var rows = await messages.GetForClaimAsync(claimId, ct);
        return rows.Select(MessageMapper.ToDto).ToList();
    }

    public async Task<ServiceResult<MessageDto>> SendAsync(CurrentUser user, Guid claimId, SendMessageRequest request, CancellationToken ct)
    {
        var loaded = await claims.LoadAccessibleAsync(user, claimId, ct);
        if (!loaded.IsSuccess) return loaded.Error!;
        var claim = loaded.Value!;

        if (claim.Status == ClaimStatus.Closed) return ClaimErrors.Closed(claim.ClaimNumber);

        var body = request.Body.Trim();
        if (body.Length == 0) return ServiceErrors.Validation("body", "Message body is required.");

        var repairer = await repairers.GetAsync(request.RepairerId!.Value, ct);
        if (repairer is null) return ServiceErrors.Validation("repairerId", "No repairer exists with this id.");
        if (repairer.Market != claim.Market)
            return ServiceErrors.Validation("repairerId", $"{repairer.Name} does not work in the {claim.Market} market.");

        var now = Now;
        var message = new RepairerMessage
        {
            Id = Guid.CreateVersion7(now),
            ClaimId = claimId,
            RepairerId = repairer.Id,
            Direction = MessageDirection.Outbound,
            Body = body,
            SentById = user.Id,
            SentAt = now,
            Status = MessageStatus.Sent,
        };

        // Deliver first, then record: we never store "Sent" for a message the partner didn't accept.
        // If the save then fails the user gets a 500 and may resend (a duplicate is possible; an outbox
        // would remove that gap and is listed in docs/FUTURE.md).
        await gateway.SendAsync(new OutboundRepairerMessage(message.Id, claim.ClaimNumber, repairer.Id, body), ct);
        await messages.AddAsync(message,
            ActivityFactory.MessageSent(claimId, user.Id, now, message.Id, RepairerRef.From(repairer)), ct);

        LogMessageSent(logger, message.Id, claimId, repairer.Id);
        return await ReloadAsync(message.Id, ct);
    }

    public async Task<ServiceResult<int>> MarkReadAsync(CurrentUser user, Guid claimId, CancellationToken ct)
    {
        var claim = await claims.LoadAccessibleAsync(user, claimId, ct);
        if (!claim.IsSuccess) return claim.Error!;

        return await messages.MarkInboundReadAsync(claimId, Now, ct);
    }

    private async Task<ServiceResult<MessageDto>> ReloadAsync(Guid messageId, CancellationToken ct)
    {
        var row = await messages.GetAsync(messageId, ct)
            ?? throw new InvalidOperationException($"Message {messageId} disappeared after insert.");
        return MessageMapper.ToDto(row);
    }

    // IDs only: message bodies are never logged (CLAUDE.md §8a).
    [LoggerMessage(Level = LogLevel.Information, Message = "Message {MessageId} sent on claim {ClaimId} to repairer {RepairerId}")]
    private static partial void LogMessageSent(ILogger logger, Guid messageId, Guid claimId, Guid repairerId);
}
