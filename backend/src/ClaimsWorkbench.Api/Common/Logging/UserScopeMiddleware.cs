using ClaimsWorkbench.Api.Common.Auth;

namespace ClaimsWorkbench.Api.Common.Logging;

/// <summary>
/// Adds <c>UserId</c> to the log scope once the request is authenticated (CLAUDE.md §8a).
/// TraceId is already in scope through the built-in activity tracking.
/// </summary>
public sealed class UserScopeMiddleware(RequestDelegate next, ILogger<UserScopeMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var userId = context.User.GetUserIdOrNull();
        if (userId is null)
        {
            await next(context);
            return;
        }

        using (logger.BeginScope(new Dictionary<string, object> { ["UserId"] = userId }))
        {
            await next(context);
        }
    }
}
