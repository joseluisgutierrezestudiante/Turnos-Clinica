using Microsoft.Extensions.Diagnostics.HealthChecks;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Api.Health;

public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly ClinicaDbContext _db;

    public DatabaseHealthCheck(ClinicaDbContext db)
    {
        _db = db;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("Conexión a MySQL OK.")
                : HealthCheckResult.Unhealthy("No se pudo conectar a MySQL.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("No se pudo conectar a MySQL.", ex);
        }
    }
}
