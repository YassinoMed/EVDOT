namespace MediaLib.Api.Infrastructure;

using MediaLib.Infrastructure.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly AppDbContext _db;

    public DatabaseHealthCheck(AppDbContext db) => _db = db;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            return await _db.Database.CanConnectAsync(cancellationToken).ConfigureAwait(false)
                ? HealthCheckResult.Healthy("La base de données est accessible.")
                : HealthCheckResult.Unhealthy("La base de données est inaccessible.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                "La base de données est inaccessible.",
                exception);
        }
    }
}
