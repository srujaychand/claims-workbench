using Microsoft.AspNetCore.Mvc.Filters;

namespace ClaimsWorkbench.Api.Common.Logging;

/// <summary>Adds <c>ClaimId</c> to the log scope on claim endpoints (CLAUDE.md §8a).</summary>
public sealed class ClaimLogScopeFilter(ILogger<ClaimLogScopeFilter> logger) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.RouteData.Values.TryGetValue("id", out var raw) && Guid.TryParse(raw?.ToString(), out var claimId))
        {
            using (logger.BeginScope(new Dictionary<string, object> { ["ClaimId"] = claimId }))
            {
                await next();
            }
            return;
        }
        await next();
    }
}
