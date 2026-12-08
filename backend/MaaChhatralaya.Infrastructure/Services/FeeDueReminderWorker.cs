using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using MaaChhatralaya.Application.Contracts;

namespace MaaChhatralaya.Infrastructure.Services;

public sealed class FeeDueReminderWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory
        _scopeFactory;

    public FeeDueReminderWorker(
        IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope =
                _scopeFactory.CreateScope();

            var service =
                scope.ServiceProvider
                    .GetRequiredService<
                        IFeeDueReminderService>();

            await service
                .ProcessRemindersAsync();

            await Task.Delay(
                TimeSpan.FromHours(24),
                stoppingToken);
        }
    }
}