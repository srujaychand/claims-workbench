using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Logging;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

/// <summary>Repairer messages on a claim. Pass-through to <see cref="IMessageService"/>.</summary>
[Route("api/v1/claims/{id:guid}/messages")]
[TypeFilter<ClaimLogScopeFilter>]
public sealed class MessagesController(IMessageService messages) : ApiControllerBase
{
    /// <summary>The conversation, oldest first.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MessageDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMessages(Guid id, CancellationToken ct) =>
        ToActionResult(await messages.GetMessagesAsync(HttpContext.GetCurrentUser(), id, ct), Ok);

    /// <summary>Send a message to a repairer in the claim's market. Delivered synchronously. No If-Match.</summary>
    [HttpPost]
    [ProducesResponseType<MessageDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Send(Guid id, SendMessageRequest request, CancellationToken ct) =>
        ToActionResult(await messages.SendAsync(HttpContext.GetCurrentUser(), id, request, ct),
            message => StatusCode(StatusCodes.Status201Created, message));

    /// <summary>Mark all unread inbound messages on the claim as read.</summary>
    [HttpPost("mark-read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct) =>
        ToActionResult(await messages.MarkReadAsync(HttpContext.GetCurrentUser(), id, ct), _ => NoContent());
}
