using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace ClaimsWorkbench.Api.Common.OpenApi;

/// <summary>
/// One place for a short label on every route and query parameter, applied to all endpoints by name.
/// Swagger UI shows the label above the field and as the input's placeholder. No example values, so
/// nothing is pre-filled. Enum parameters need no label beyond their dropdown of values.
/// </summary>
public sealed class ParameterDocsTransformer : IOpenApiOperationTransformer
{
    private static readonly Dictionary<string, string> Labels = new(StringComparer.Ordinal)
    {
        ["id"] = "Claim ID (GUID)",
        ["documentId"] = "Document ID (GUID)",
        ["assignedTo"] = "Adjuster ID (GUID) or \"unassigned\"",
        ["search"] = "Claim number, claimant, policy or registration",
        ["sort"] = "slaDueDate, priority, reportedAt, claimNumber or estimatedAmount; prefix - for descending",
        ["page"] = "Page number, from 1",
        ["pageSize"] = "Items per page, max 100",
    };

    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken ct)
    {
        foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
        {
            if (parameter.Name is not null && Labels.TryGetValue(parameter.Name, out var label))
                parameter.Description = label;
        }
        return Task.CompletedTask;
    }
}
