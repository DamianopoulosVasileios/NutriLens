using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NutriLens.FoodCatalog.Infrastructure.Persistence;

namespace NutriLens.API.HealthCheck;

public sealed class FoodCatalogReadinessCheck(FoodCatalogDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Database.CanConnectAsync(cancellationToken))
            return HealthCheckResult.Unhealthy("FoodCatalog database is unavailable.");

        if (!dbContext.Database.GetMigrations().Any())
            return HealthCheckResult.Unhealthy("No database migrations have been defined.");

        var pendingMigrations = (await dbContext.Database
            .GetPendingMigrationsAsync(cancellationToken))
            .ToArray();

        if (pendingMigrations.Length > 0)
            return HealthCheckResult.Unhealthy($"Pending migrations: {string.Join(", ", pendingMigrations)}");

        return HealthCheckResult.Healthy("Database is available with no pending migrations.");
    }
}

