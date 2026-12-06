using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ClaimsWorkbench.Api.Infrastructure;

/// <summary>Healthy when the database accepts a connection. Avoids an extra NuGet package for one call.</summary>
public sealed class DatabaseHealthCheck(ClaimsDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Database is not reachable.");
}
