using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace ClaimsWorkbench.Api.Common.OpenApi;

/// <summary>
/// Enums are serialised as strings (CLAUDE.md §6), but the generated schema lists only their values, so
/// Swagger UI shows the type as "any". This marks enum schemas as <c>string</c>.
/// </summary>
public sealed class EnumSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken ct)
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (type.IsEnum && schema.Enum is { Count: > 0 })
            schema.Type = JsonSchemaType.String;
        return Task.CompletedTask;
    }
}
