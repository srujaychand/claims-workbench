using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Dtos;

/// <summary>One timeline entry (contract §5.3). <see cref="Data"/> depends on <see cref="Type"/>.</summary>
public sealed record ActivityDto(
    Guid Id,
    ActivityType Type,
    UserRef? CreatedBy,
    DateTime CreatedAt,
    string Summary,
    JsonElement Data);

/// <summary><c>POST /claims/{id}/notes</c>.</summary>
public sealed class AddNoteRequest
{
    [Required, MaxLength(2000)]
    public string Text { get; init; } = "";
}
