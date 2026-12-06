using ClaimsWorkbench.Api.Common.Logging;

namespace ClaimsWorkbench.Api.Common.Errors;

public static class ProblemDetailsSetup
{
    /// <summary>
    /// RFC 9457 ProblemDetails for every error (including MVC validation errors and status-code pages),
    /// always with <c>traceId</c> set to the same W3C trace ID as the <c>X-Trace-Id</c> header.
    /// Unhandled exceptions get a generic 500 with no exception message or stack trace.
    /// </summary>
    public static IServiceCollection AddWorkbenchProblemDetails(this IServiceCollection services) =>
        services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
        {
            ctx.ProblemDetails.Extensions["traceId"] = TraceIds.Current(ctx.HttpContext);

            // Never leak exception details, in any environment.
            if (ctx.ProblemDetails.Status >= StatusCodes.Status500InternalServerError)
            {
                ctx.ProblemDetails.Title = "An unexpected error occurred.";
                ctx.ProblemDetails.Detail = "Quote the traceId when reporting this problem.";
                ctx.ProblemDetails.Extensions.Remove("exception");
            }
        });
}
