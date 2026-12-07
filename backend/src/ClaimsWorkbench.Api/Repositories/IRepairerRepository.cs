using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>Read access to partner repairers (reference data).</summary>
public interface IRepairerRepository
{
    Task<Repairer?> GetAsync(Guid repairerId, CancellationToken ct);

    /// <summary>All repairers, or only one market's, ordered by name.</summary>
    Task<IReadOnlyList<Repairer>> GetAllAsync(Market? market, CancellationToken ct);
}
