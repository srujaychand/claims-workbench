using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Dtos;

namespace ClaimsWorkbench.Api.Services;

/// <summary>The claim timeline and notes.</summary>
public interface IActivityService
{
    Task<ServiceResult<IReadOnlyList<ActivityDto>>> GetTimelineAsync(CurrentUser user, Guid claimId, CancellationToken ct);

    /// <summary>Appends a <c>NoteAdded</c> activity. Allowed in any status; no If-Match (append-only).</summary>
    Task<ServiceResult<ActivityDto>> AddNoteAsync(CurrentUser user, Guid claimId, AddNoteRequest request, CancellationToken ct);
}
