using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Common.Results;

/// <summary>
/// Base for all API controllers: maps a <see cref="ServiceResult{T}"/> to HTTP. Errors become ProblemDetails
/// (or ValidationProblemDetails) through the framework factory, so <c>traceId</c> is always added.
/// </summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult ToActionResult<T>(ServiceResult<T> result, Func<T, IActionResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value!) : ToProblem(result.Error!);

    protected IActionResult ToProblem(ServiceError error)
    {
        var status = StatusFor(error.Kind);

        if (error.Errors is { Count: > 0 })
        {
            var modelState = new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary();
            foreach (var (field, messages) in error.Errors)
                foreach (var message in messages)
                    modelState.AddModelError(field, message);
            var validation = ProblemDetailsFactory.CreateValidationProblemDetails(HttpContext, modelState, status, error.Title, detail: error.Detail);
            return new ObjectResult(validation) { StatusCode = status };
        }

        var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, status, error.Title, detail: error.Detail);
        if (error.Extensions is not null)
            foreach (var (key, value) in error.Extensions)
                problem.Extensions[key] = value;
        return new ObjectResult(problem) { StatusCode = status };
    }

    /// <summary>
    /// The version from <c>If-Match</c> (an ETag such as <c>"7"</c>). Missing → 428; malformed → 400.
    /// Required on every request that changes the claim row (contract §1).
    /// </summary>
    protected ServiceResult<uint> ReadIfMatchVersion()
    {
        var header = Request.Headers.IfMatch.ToString().Trim();
        if (header.Length == 0)
            return new ServiceError(ErrorKind.PreconditionRequired, "If-Match header required",
                "Send the claim's ETag from GET /claims/{id} in the If-Match header.");

        var value = header.StartsWith("W/", StringComparison.Ordinal) ? header[2..] : header;
        return uint.TryParse(value.Trim('"'), out var version)
            ? version
            : ServiceErrors.Validation("If-Match", "If-Match must be the claim's ETag, e.g. \"7\".");
    }

    private static int StatusFor(ErrorKind kind) => kind switch
    {
        ErrorKind.Validation => StatusCodes.Status400BadRequest,
        ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
        ErrorKind.NotFound => StatusCodes.Status404NotFound,
        ErrorKind.Conflict => StatusCodes.Status409Conflict,
        ErrorKind.BusinessRule => StatusCodes.Status422UnprocessableEntity,
        ErrorKind.PreconditionRequired => StatusCodes.Status428PreconditionRequired,
        _ => StatusCodes.Status500InternalServerError,
    };
}
