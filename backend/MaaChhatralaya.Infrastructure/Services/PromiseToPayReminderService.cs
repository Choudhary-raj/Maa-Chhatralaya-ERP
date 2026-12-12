using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Infrastructure.Services;

public sealed class PromiseToPayReminderWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory
        _scopeFactory;

    private readonly ILogger<PromiseToPayReminderWorker> _logger;

    public PromiseToPayReminderWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<PromiseToPayReminderWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var stopwatch = Stopwatch.StartNew();
            _logger.LogInformation(
                MonitoringEvents.WorkerStarted,
                "{WorkerName} starting.",
                nameof(PromiseToPayReminderWorker));

            try
            {
                var processed =
                    await ProcessTenantsOnceAsync(stoppingToken);
                stopwatch.Stop();
                _logger.LogInformation(
                    MonitoringEvents.WorkerCompleted,
                    "{WorkerName} completed in {ElapsedMilliseconds} ms. Processed={ProcessedCount}.",
                    nameof(PromiseToPayReminderWorker),
                    stopwatch.ElapsedMilliseconds,
                    processed);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                stopwatch.Stop();
                _logger.LogError(
                    MonitoringEvents.WorkerFailed,
                    exception,
                    "{WorkerName} failed after {ElapsedMilliseconds} ms.",
                    nameof(PromiseToPayReminderWorker),
                    stopwatch.ElapsedMilliseconds);
            }

            await Task.Delay(
                TimeSpan.FromHours(24),
                stoppingToken);
        }
    }

    public async Task<int> ProcessTenantsOnceAsync(
        CancellationToken cancellationToken = default)
    {
        await using var catalogScope =
            _scopeFactory.CreateAsyncScope();
        var tenantIds = await catalogScope.ServiceProvider
            .GetRequiredService<ITenantRepository>()
            .GetActiveTenantIdsAsync();

        var processedTotal = 0;
        foreach (var tenantId in tenantIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var tenantStopwatch = Stopwatch.StartNew();

            try
            {
                await using var tenantScope =
                    _scopeFactory.CreateAsyncScope();
                tenantScope.ServiceProvider
                    .GetRequiredService<IBackgroundTenantExecutionContext>()
                    .SetTenantId(tenantId);

                var service = tenantScope.ServiceProvider
                    .GetRequiredService<IPromiseToPayReminderService>();
                processedTotal += await service.ProcessRemindersAsync();
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                tenantStopwatch.Stop();
                _logger.LogError(
                    MonitoringEvents.WorkerFailed,
                    exception,
                    "{WorkerName} failed for TenantId={TenantId} after {ElapsedMilliseconds} ms.",
                    nameof(PromiseToPayReminderWorker),
                    tenantId,
                    tenantStopwatch.ElapsedMilliseconds);
                continue;
            }

            tenantStopwatch.Stop();
        }

        return processedTotal;
    }
}