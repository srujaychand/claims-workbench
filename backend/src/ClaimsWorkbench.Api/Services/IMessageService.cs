using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Dtos;

namespace ClaimsWorkbench.Api.Services;

/// <summary>Messages between adjusters and partner repairers.</summary>
public interface IMessageService
{
    Task<ServiceResult<IReadOnlyList<MessageDto>>> GetMessagesAsync(CurrentUser user, Guid claimId, CancellationToken ct);

    /// <summary>Delivers synchronously through <see cref="IRepairerGateway"/>, then records it as <c>Sent</c>.</summary>
    Task<ServiceResult<MessageDto>> SendAsync(CurrentUser user, Guid claimId, SendMessageRequest request, CancellationToken ct);

    /// <summary>Marks the claim's unread inbound messages as read. Returns how many were marked.</summary>
    Task<ServiceResult<int>> MarkReadAsync(CurrentUser user, Guid claimId, CancellationToken ct);
}
