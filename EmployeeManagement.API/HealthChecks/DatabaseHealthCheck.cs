using EmployeeManagement.API.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EmployeeManagement.API.HealthChecks
{
    /// <summary>
    /// Readiness health check verifying SQL Server connectivity via AppDbContext.
    /// </summary>
    public class DatabaseHealthCheck : IHealthCheck
    {
        private readonly AppDbContext _context;

        public DatabaseHealthCheck(AppDbContext context)
        {
            _context = context;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var canConnect = await _context.Database.CanConnectAsync(cancellationToken);

                return canConnect
                    ? HealthCheckResult.Healthy("SQL Server database is reachable.")
                    : HealthCheckResult.Unhealthy("SQL Server database is unreachable.");
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy("SQL Server health check failed.", ex);
            }
        }
    }
}
