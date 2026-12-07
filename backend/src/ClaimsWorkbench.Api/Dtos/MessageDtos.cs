using System.ComponentModel.DataAnnotations;
using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Dtos;

/// <summary>A repairer message (contract §5.5).</summary>
public sealed record MessageDto(
    Guid Id,
    RepairerRef Repairer,
    MessageDirection Direction,
    string Body,
    UserRef? SentBy,
    DateTime SentAt,
    MessageStatus Status,
    DateTime? ReadAt);

/// <summary><c>POST /claims/{id}/messages</c>.</summary>
public sealed class SendMessageRequest
{
    [Required]
    public Guid? RepairerId { get; init; }

    [Required, MaxLength(4000)]
    public string Body { get; init; } = "";
}
