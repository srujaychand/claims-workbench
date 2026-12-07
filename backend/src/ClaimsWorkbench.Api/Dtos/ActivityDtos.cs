using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Dtos;

/// <summary>One timeline entry. The shape of <c>data</c> depends on <c>type</c>.</summary>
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
    /// <summary>The note, 1–2000 characters.</summary>
    /// <example>Called claimant; photos to follow by Friday.</example>
    [Required, MaxLength(2000)]
    public string Text { get; init; } = "";
}
