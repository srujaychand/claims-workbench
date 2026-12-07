using System.Text.Json;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Repositories;

namespace ClaimsWorkbench.Api.Mappers;

public static class ActivityMapper
{
    public static ActivityDto ToDto(ActivityRow row) => new(
        row.Id,
        row.Type,
        row.CreatedById is { } id ? new UserRef(id, row.CreatedByName ?? "") : null,
        row.CreatedAt,
        row.Summary,
        ParseData(row.DataJson));

    /// <summary>The stored jsonb payload, returned as JSON (not as an escaped string).</summary>
    private static JsonElement ParseData(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
