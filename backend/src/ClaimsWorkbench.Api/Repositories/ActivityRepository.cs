using System.Linq.Expressions;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>EF Core implementation of <see cref="IActivityRepository"/>.</summary>
public sealed class ActivityRepository(ClaimsDbContext db) : IActivityRepository
{
    private static readonly Expression<Func<ClaimActivity, ActivityRow>> ToRow = a => new ActivityRow(
        a.Id,
        a.Type,
        a.CreatedById,
        a.CreatedBy != null ? a.CreatedBy.FullName : null,
        a.CreatedAt,
        a.Summary,
        a.DataJson);

    public async Task<IReadOnlyList<ActivityRow>> GetForClaimAsync(Guid claimId, CancellationToken ct) =>
        await db.ClaimActivities.AsNoTracking()
            .Where(a => a.ClaimId == claimId)
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)   // v7 GUIDs are time-ordered: stable for equal timestamps
            .Select(ToRow)
            .ToListAsync(ct);

    public Task<ActivityRow?> GetAsync(Guid activityId, CancellationToken ct) =>
        db.ClaimActivities.AsNoTracking().Where(a => a.Id == activityId).Select(ToRow).FirstOrDefaultAsync(ct);

    public async Task AddAsync(ClaimActivity activity, CancellationToken ct)
    {
        db.ClaimActivities.Add(activity);
        await db.SaveChangesAsync(ct);
    }
}
