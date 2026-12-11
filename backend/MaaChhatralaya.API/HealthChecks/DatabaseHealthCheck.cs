using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MaaChhatralaya.API.HealthChecks;

public sealed class DatabaseHealthCheck(
    HostelDbContext dbContext,
    ILogger<DatabaseHealthCheck> logger) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (await dbContext.Database.CanConnectAsync(cancellationToken))
            {
                return HealthCheckResult.Healthy();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(
                MonitoringEvents.DatabaseUnhealthy,
                "Database readiness check failed. Reason={Reason}",
                "TimedOut");
            throw;
        }
        catch (Exception)
        {
            // Fall through: treated as a connection failure without exposing details.
        }

        logger.LogWarning(
            MonitoringEvents.DatabaseUnhealthy,
            "Database readiness check failed. Reason={Reason}",
            "ConnectionFailed");
        return HealthCheckResult.Unhealthy();
    }
}
