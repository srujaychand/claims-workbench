using System.Linq.Expressions;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IClaimRepository"/>. Filtering, sorting, paging and projection run in
/// PostgreSQL; unread counts and last activity are computed from child tables, never stored on the claim.
/// </summary>
public sealed class ClaimRepository(ClaimsDbContext db) : IClaimRepository
{
    private const string LikeEscape = "\\";

    private static readonly Expression<Func<Claim, ClaimListRow>> ToListRow = c => new ClaimListRow(
        c.Id,
        c.ClaimNumber,
        c.ClaimantName,
        c.LossType,
        c.Market,
        c.Status,
        c.Priority,
        c.AssignedAdjusterId,
        c.AssignedAdjuster != null ? c.AssignedAdjuster.FullName : null,
        c.ReportedAt,
        c.SlaDueDate,
        c.ClosedAt,
        c.Currency,
        c.EstimatedAmount,
        c.ApprovedAmount,
        c.Messages.Count(m => m.Direction == MessageDirection.Inbound && m.ReadAt == null),
        c.Activities.Max(a => (DateTime?)a.CreatedAt) ?? c.ReportedAt);

    /// <summary>Severity rank so "priority" sorts Urgent > High > Medium > Low, not alphabetically.</summary>
    private static readonly Expression<Func<Claim, int>> PriorityRank = c =>
        c.Priority == Priority.Urgent ? 3 : c.Priority == Priority.High ? 2 : c.Priority == Priority.Medium ? 1 : 0;

    public async Task<(IReadOnlyList<ClaimListRow> Rows, int TotalCount)> GetCaseloadPageAsync(CaseloadFilter f, CancellationToken ct)
    {
        var query = Scoped(f.Scope);

        // Closed claims are hidden unless the status filter asks for them (contract §5.2).
        query = f.Statuses.Count > 0
            ? query.Where(c => f.Statuses.Contains(c.Status))
            : query.Where(c => c.Status != ClaimStatus.Closed);

        if (f.Markets.Count > 0) query = query.Where(c => f.Markets.Contains(c.Market));
        if (f.LossType is { } lossType) query = query.Where(c => c.LossType == lossType);
        if (f.Priorities.Count > 0) query = query.Where(c => f.Priorities.Contains(c.Priority));

        // Same definition as ClaimRules.IsSlaOverdue.
        if (f.SlaOverdue is true) query = query.Where(c => c.Status != ClaimStatus.Closed && c.SlaDueDate < f.Now);
        if (f.SlaOverdue is false) query = query.Where(c => c.Status == ClaimStatus.Closed || c.SlaDueDate >= f.Now);

        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var pattern = "%" + EscapeLike(f.Search.Trim()) + "%";
            query = query.Where(c =>
                EF.Functions.ILike(c.ClaimNumber, pattern, LikeEscape) ||
                EF.Functions.ILike(c.ClaimantName, pattern, LikeEscape) ||
                EF.Functions.ILike(c.Policy.PolicyNumber, pattern, LikeEscape) ||
                (c.VehicleRegistration != null && EF.Functions.ILike(c.VehicleRegistration, pattern, LikeEscape)));
        }

        var total = await query.CountAsync(ct);

        var rows = await Sort(query, f.Sort, f.Descending)
            .ThenBy(c => c.ClaimNumber)   // stable paging
            .Skip((f.Page - 1) * f.PageSize)
            .Take(f.PageSize)
            .Select(ToListRow)
            .ToListAsync(ct);

        return (rows, total);
    }

    public async Task<IReadOnlyList<ClaimSummaryRow>> GetSummaryRowsAsync(ClaimScope scope, CancellationToken ct) =>
        await Scoped(scope)
            .Select(c => new ClaimSummaryRow(
                c.Status,
                c.SlaDueDate,
                c.Messages.Count(m => m.Direction == MessageDirection.Inbound && m.ReadAt == null)))
            .ToListAsync(ct);

    public async Task<ClaimDetailData?> GetDetailAsync(Guid claimId, CancellationToken ct)
    {
        var claim = await db.Claims.AsNoTracking()
            .Include(c => c.AssignedAdjuster)
            .FirstOrDefaultAsync(c => c.Id == claimId, ct);
        if (claim is null) return null;

        var unread = await db.RepairerMessages
            .CountAsync(m => m.ClaimId == claimId && m.Direction == MessageDirection.Inbound && m.ReadAt == null, ct);
        var lastActivity = await db.ClaimActivities
            .Where(a => a.ClaimId == claimId)
            .MaxAsync(a => (DateTime?)a.CreatedAt, ct);

        return new ClaimDetailData(claim, unread, lastActivity ?? claim.ReportedAt);
    }

    public Task<ClaimAccessRow?> GetAccessRowAsync(Guid claimId, CancellationToken ct) =>
        db.Claims.AsNoTracking()
            .Where(c => c.Id == claimId)
            .Select(c => new ClaimAccessRow(c.Id, c.ClaimNumber, c.AssignedAdjusterId, c.Status, c.Market))
            .FirstOrDefaultAsync(ct);

    public Task<Claim?> GetForUpdateAsync(Guid claimId, CancellationToken ct) =>
        db.Claims.FirstOrDefaultAsync(c => c.Id == claimId, ct);

    public async Task<uint?> GetVersionAsync(Guid claimId, CancellationToken ct) =>
        await db.Claims.AsNoTracking().Where(c => c.Id == claimId).Select(c => (uint?)c.Version).FirstOrDefaultAsync(ct);

    public void AddActivity(ClaimActivity activity) => db.ClaimActivities.Add(activity);

    public async Task<bool> TrySaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);   // one implicit transaction: claim update + activity insert
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    private IQueryable<Claim> Scoped(ClaimScope scope)
    {
        var query = db.Claims.AsNoTracking();
        if (scope.RestrictToAdjusterId is { } adjusterId) query = query.Where(c => c.AssignedAdjusterId == adjusterId);
        if (scope.AssignedToAdjusterId is { } assignedTo) query = query.Where(c => c.AssignedAdjusterId == assignedTo);
        if (scope.UnassignedOnly) query = query.Where(c => c.AssignedAdjusterId == null);
        return query;
    }

    private static IOrderedQueryable<Claim> Sort(IQueryable<Claim> query, ClaimSortField field, bool descending) => field switch
    {
        ClaimSortField.Priority => descending ? query.OrderByDescending(PriorityRank) : query.OrderBy(PriorityRank),
        ClaimSortField.ReportedAt => descending ? query.OrderByDescending(c => c.ReportedAt) : query.OrderBy(c => c.ReportedAt),
        ClaimSortField.ClaimNumber => descending ? query.OrderByDescending(c => c.ClaimNumber) : query.OrderBy(c => c.ClaimNumber),
        ClaimSortField.EstimatedAmount => descending ? query.OrderByDescending(c => c.EstimatedAmount) : query.OrderBy(c => c.EstimatedAmount),
        _ => descending ? query.OrderByDescending(c => c.SlaDueDate) : query.OrderBy(c => c.SlaDueDate),
    };

    /// <summary>Treat the user's search text literally: escape LIKE wildcards.</summary>
    private static string EscapeLike(string value) =>
        value.Replace(LikeEscape, LikeEscape + LikeEscape).Replace("%", LikeEscape + "%").Replace("_", LikeEscape + "_");
}
