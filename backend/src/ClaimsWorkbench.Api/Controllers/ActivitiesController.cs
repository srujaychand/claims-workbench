using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Logging;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

/// <summary>Claim timeline and notes. Pass-through to <see cref="IActivityService"/>.</summary>
[Route("api/v1/claims/{id:guid}")]
[TypeFilter<ClaimLogScopeFilter>]
public sealed class ActivitiesController(IActivityService activities) : ApiControllerBase
{
    /// <summary>The timeline, newest first. Not paged.</summary>
    [HttpGet("activities")]
    [ProducesResponseType<IReadOnlyList<ActivityDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTimeline(Guid id, CancellationToken ct) =>
        ToActionResult(await activities.GetTimelineAsync(HttpContext.GetCurrentUser(), id, ct), Ok);

    /// <summary>Add a note. No If-Match: appending a child doesn't change the claim row.</summary>
    [HttpPost("notes")]
    [ProducesResponseType<ActivityDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddNote(Guid id, AddNoteRequest request, CancellationToken ct) =>
        ToActionResult(await activities.AddNoteAsync(HttpContext.GetCurrentUser(), id, request, ct),
            note => StatusCode(StatusCodes.Status201Created, note));
}
