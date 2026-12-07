namespace ClaimsWorkbench.Api.Common.Results;

/// <summary>Kinds of expected failure a service can report. Controllers map each to one HTTP status.</summary>
public enum ErrorKind
{
    Validation,             // 400
    Unauthorized,           // 401
    Forbidden,              // 403
    NotFound,               // 404
    Conflict,               // 409
    BusinessRule,           // 422
    PreconditionRequired,   // 428
}

/// <summary>
/// An expected failure from a service: no HTTP types, so services stay independent of the web layer.
/// <paramref name="Errors"/> holds field errors (camelCase keys) for validation; <paramref name="Extensions"/>
/// holds extra ProblemDetails members (e.g. <c>allowedTransitions</c>, <c>currentVersion</c>).
/// </summary>
public sealed record ServiceError(
    ErrorKind Kind,
    string Title,
    string? Detail = null,
    IReadOnlyDictionary<string, string[]>? Errors = null,
    IReadOnlyDictionary<string, object?>? Extensions = null);

/// <summary>Either a value or a <see cref="ServiceError"/>.</summary>
public sealed class ServiceResult<T>
{
    private ServiceResult(T? value, ServiceError? error) => (Value, Error) = (value, error);

    public T? Value { get; }
    public ServiceError? Error { get; }
    public bool IsSuccess => Error is null;

    public static ServiceResult<T> Success(T value) => new(value, null);
    public static ServiceResult<T> Failure(ServiceError error) => new(default, error);

    public static implicit operator ServiceResult<T>(T value) => Success(value);
    public static implicit operator ServiceResult<T>(ServiceError error) => Failure(error);
}
