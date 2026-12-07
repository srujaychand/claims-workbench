using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

/// <summary>Reference data for dropdowns. Pass-through to <see cref="IReferenceService"/>.</summary>
[Route("api/v1")]
public sealed class ReferenceController(IReferenceService reference) : ApiControllerBase
{
    /// <summary>Partner repairers, optionally for one market.</summary>
    [HttpGet("repairers")]
    [ProducesResponseType<IReadOnlyList<RepairerDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRepairers([FromQuery(Name = "market")] Market? market, CancellationToken ct) =>
        ToActionResult(await reference.GetRepairersAsync(market, ct), Ok);

    /// <summary>Adjusters for the reassign dropdown. Supervisor only.</summary>
    [HttpGet("adjusters")]
    [Authorize(Roles = Roles.Supervisor)]
    [ProducesResponseType<IReadOnlyList<AdjusterDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAdjusters(CancellationToken ct) =>
        ToActionResult(await reference.GetAdjustersAsync(HttpContext.GetCurrentUser(), ct), Ok);
}
