using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Logging;
using ClaimsWorkbench.Api.Common.Paging;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

/// <summary>Claims endpoints. Pass-through: bind, call <see cref="IClaimService"/>, map the result to HTTP.</summary>
[Route("api/v1/claims")]
[TypeFilter<ClaimLogScopeFilter>]
public sealed class ClaimsController(IClaimService claims) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<ClaimListItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCaseload([FromQuery] CaseloadQuery query, CancellationToken ct) =>
        ToActionResult(await claims.GetCaseloadAsync(HttpContext.GetCurrentUser(), query, ct), Ok);

    [HttpGet("summary")]
    [ProducesResponseType<ClaimSummaryDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary([FromQuery] string? assignedTo, CancellationToken ct) =>
        ToActionResult(await claims.GetSummaryAsync(HttpContext.GetCurrentUser(), assignedTo, ct), Ok);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ClaimDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDetail(Guid id, CancellationToken ct) =>
        ToActionResult(await claims.GetDetailAsync(HttpContext.GetCurrentUser(), id, ct), WithETag);

    /// <summary>200 with the claim and its <c>ETag</c> (the claim version).</summary>
    private OkObjectResult WithETag(ClaimDetailDto claim)
    {
        Response.Headers.ETag = $"\"{claim.Version}\"";
        return Ok(claim);
    }
}
