using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Infrastructure;

/// <summary>
/// The single application database context. Entities and configurations arrive in build step 3.
/// </summary>
public sealed class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClaimsDbContext).Assembly);
    }
}
