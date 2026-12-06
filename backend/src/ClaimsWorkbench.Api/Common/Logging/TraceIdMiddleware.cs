using System.Diagnostics;

namespace ClaimsWorkbench.Api.Common.Logging;

/// <summary>
/// Adds the W3C trace ID of the current request as an <c>X-Trace-Id</c> response header.
/// The same value appears in every log line (scope) and in every ProblemDetails <c>traceId</c>.
/// An incoming <c>traceparent</c> header is honoured by ASP.NET Core automatically.
/// </summary>
public sealed class TraceIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Trace-Id";

    public Task InvokeAsync(HttpContext context)
    {
        var traceId = TraceIds.Current(context);
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = traceId;
            return Task.CompletedTask;
        });
        return next(context);
    }
}

public static class TraceIds
{
    /// <summary>The 32-hex-character W3C trace ID, falling back to the request identifier.</summary>
    public static string Current(HttpContext context) =>
        Activity.Current?.TraceId.ToHexString() ?? context.TraceIdentifier;
}
