using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Logging;
using ClaimsWorkbench.Api.Common.Paging;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

/// <summary>Claims endpoints. Pass-through: bind, call <see cref="IClaimService"/>, map the result to HTTP.</summary>
[Route("api/v1/claims")]
[TypeFilter<ClaimLogScopeFilter>]
public sealed class ClaimsController(IClaimService claims) : ApiControllerBase
{
    /// <summary>The caseload: filtered, sorted and paged.</summary>
    /// <remarks>Adjusters see only their own claims; supervisors see all. Closed claims are hidden unless <c>status</c> includes Closed.</remarks>
    [HttpGet]
    [ProducesResponseType<PagedResult<ClaimListItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCaseload([FromQuery] CaseloadQuery query, CancellationToken ct) =>
        ToActionResult(await claims.GetCaseloadAsync(HttpContext.GetCurrentUser(), query, ct), Ok);

    /// <summary>Summary counts for the caseload chips.</summary>
    [HttpGet("summary")]
    [ProducesResponseType<ClaimSummaryDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary([FromQuery] string? assignedTo, CancellationToken ct) =>
        ToActionResult(await claims.GetSummaryAsync(HttpContext.GetCurrentUser(), assignedTo, ct), Ok);

    /// <summary>One claim with its policy snapshot and allowed transitions.</summary>
    /// <remarks>The <c>ETag</c> response header is the claim version: send it back as <c>If-Match</c> on PUT, transitions and assign.</remarks>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ClaimDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDetail(Guid id, CancellationToken ct) =>
        ToActionResult(await claims.GetDetailAsync(HttpContext.GetCurrentUser(), id, ct), WithETag);

    /// <summary>Edit claim details (full replacement of the editable set). Requires If-Match.</summary>
    /// <remarks>Send the <c>ETag</c> from GET /api/v1/claims/{id} in the <c>If-Match</c> header, e.g. <c>"873"</c>.</remarks>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<ClaimDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> Update(Guid id, UpdateClaimRequest request, CancellationToken ct)
    {
        var version = ReadIfMatchVersion();
        if (!version.IsSuccess) return ToProblem(version.Error!);
        return ToActionResult(await claims.UpdateAsync(HttpContext.GetCurrentUser(), id, version.Value, request, ct), WithETag);
    }

    /// <summary>Change status through the server-enforced lifecycle. Requires If-Match.</summary>
    /// <remarks>Pick <c>toStatus</c> from the claim's <c>allowedTransitions</c>. Send the claim's <c>ETag</c> as <c>If-Match</c>.</remarks>
    [HttpPost("{id:guid}/transitions")]
    [ProducesResponseType<ClaimDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> Transition(Guid id, TransitionRequest request, CancellationToken ct)
    {
        var version = ReadIfMatchVersion();
        if (!version.IsSuccess) return ToProblem(version.Error!);
        return ToActionResult(await claims.TransitionAsync(HttpContext.GetCurrentUser(), id, version.Value, request, ct), WithETag);
    }

    /// <summary>Assign or reassign the claim. Supervisor only. Requires If-Match.</summary>
    /// <remarks>Send the claim's <c>ETag</c> as <c>If-Match</c>. The adjuster must cover the claim's market.</remarks>
    [HttpPost("{id:guid}/assign")]
    [Authorize(Roles = Roles.Supervisor)]
    [ProducesResponseType<ClaimDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> Assign(Guid id, AssignRequest request, CancellationToken ct)
    {
        var version = ReadIfMatchVersion();
        if (!version.IsSuccess) return ToProblem(version.Error!);
        return ToActionResult(await claims.AssignAsync(HttpContext.GetCurrentUser(), id, version.Value, request, ct), WithETag);
    }

    /// <summary>200 with the claim and its <c>ETag</c> (the claim version).</summary>
    private OkObjectResult WithETag(ClaimDetailDto claim)
    {
        Response.Headers.ETag = $"\"{claim.Version}\"";
        return Ok(claim);
    }
}
