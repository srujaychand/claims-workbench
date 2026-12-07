using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>EF Core implementation of <see cref="IRepairerRepository"/>.</summary>
public sealed class RepairerRepository(ClaimsDbContext db) : IRepairerRepository
{
    public Task<Repairer?> GetAsync(Guid repairerId, CancellationToken ct) =>
        db.Repairers.AsNoTracking().FirstOrDefaultAsync(r => r.Id == repairerId, ct);

    public async Task<IReadOnlyList<Repairer>> GetAllAsync(Market? market, CancellationToken ct)
    {
        var query = db.Repairers.AsNoTracking();
        if (market is { } m) query = query.Where(r => r.Market == m);
        return await query.OrderBy(r => r.Name).ToListAsync(ct);
    }
}
