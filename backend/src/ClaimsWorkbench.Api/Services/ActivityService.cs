using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Mappers;
using ClaimsWorkbench.Api.Repositories;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Timeline and notes. A note is only an activity row: it never touches the claim row, so it can't cause
/// a version conflict for someone editing the claim (CLAUDE.md §6).
/// </summary>
public sealed partial class ActivityService(
    IClaimRepository claims,
    IActivityRepository activities,
    TimeProvider clock,
    ILogger<ActivityService> logger) : IActivityService
{
    public async Task<ServiceResult<IReadOnlyList<ActivityDto>>> GetTimelineAsync(CurrentUser user, Guid claimId, CancellationToken ct)
    {
        var claim = await claims.LoadAccessibleAsync(user, claimId, ct);
        if (!claim.IsSuccess) return claim.Error!;

        var rows = await activities.GetForClaimAsync(claimId, ct);
        return rows.Select(ActivityMapper.ToDto).ToList();
    }

    public async Task<ServiceResult<ActivityDto>> AddNoteAsync(CurrentUser user, Guid claimId, AddNoteRequest request, CancellationToken ct)
    {
        var claim = await claims.LoadAccessibleAsync(user, claimId, ct);
        if (!claim.IsSuccess) return claim.Error!;

        var text = request.Text.Trim();
        if (text.Length == 0) return ServiceErrors.Validation("text", "Note text is required.");

        var activity = ActivityFactory.NoteAdded(claimId, user.Id, clock.GetUtcNow().UtcDateTime, text);
        await activities.AddAsync(activity, ct);

        LogNoteAdded(logger, claimId, activity.Id);   // the note text itself is never logged (CLAUDE.md §8a)
        var row = await activities.GetAsync(activity.Id, ct)
            ?? throw new InvalidOperationException($"Activity {activity.Id} disappeared after insert.");
        return ActivityMapper.ToDto(row);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Note {ActivityId} added to claim {ClaimId}")]
    private static partial void LogNoteAdded(ILogger logger, Guid claimId, Guid activityId);
}
