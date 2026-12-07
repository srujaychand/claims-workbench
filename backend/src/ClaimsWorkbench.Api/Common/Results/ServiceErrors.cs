namespace ClaimsWorkbench.Api.Common.Results;

public static class ServiceErrors
{
    public const string ValidationTitle = "One or more validation errors occurred.";

    public static ServiceError Validation(IReadOnlyDictionary<string, string[]> errors) =>
        new(ErrorKind.Validation, ValidationTitle, Errors: errors);

    public static ServiceError Validation(string field, string message) =>
        Validation(new Dictionary<string, string[]> { [field] = [message] });
}
