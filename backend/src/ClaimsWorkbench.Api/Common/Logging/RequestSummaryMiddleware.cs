using System.Diagnostics;
using System.Security.Claims;

namespace ClaimsWorkbench.Api.Common.Logging;

/// <summary>
/// Writes one summary line per request: method, route template (never the raw URL), status,
/// duration and user ID. TraceId comes from the logging scope. Level follows CLAUDE.md §8a:
/// Information for success, Warning for 401/403/409/422, Error for 5xx.
/// Runs after routing so the route template is known, and reads the user after the rest of the
/// pipeline has run so authenticated requests carry their UserId.
/// </summary>
public sealed partial class RequestSummaryMiddleware(RequestDelegate next, ILogger<RequestSummaryMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var start = Stopwatch.GetTimestamp();
        var failed = false;
        try
        {
            await next(context);
        }
        catch
        {
            failed = true;   // the exception handler outside us turns this into a 500
            throw;
        }
        finally
        {
            var status = failed ? StatusCodes.Status500InternalServerError : context.Response.StatusCode;
            var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "(unmatched)";
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "-";
            var elapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

            LogRequest(logger, LevelFor(status), context.Request.Method, route, status, elapsedMs, userId);
        }
    }

    private static LogLevel LevelFor(int status) => status switch
    {
        >= 500 => LogLevel.Error,
        401 or 403 or 409 or 422 => LogLevel.Warning,
        _ => LogLevel.Information,
    };

    [LoggerMessage(EventId = 1000, Message = "HTTP {Method} {Route} responded {StatusCode} in {ElapsedMs:0.0} ms (user {UserId})")]
    private static partial void LogRequest(ILogger logger, LogLevel level, string method, string route, int statusCode, double elapsedMs, string userId);
}
