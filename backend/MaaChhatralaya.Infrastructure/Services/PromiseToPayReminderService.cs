using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;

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
                using var scope =
                    _scopeFactory.CreateScope();

                var service =
                    scope.ServiceProvider
                        .GetRequiredService<
                            IPromiseToPayReminderService>();

                var processed = await service.ProcessRemindersAsync();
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
}