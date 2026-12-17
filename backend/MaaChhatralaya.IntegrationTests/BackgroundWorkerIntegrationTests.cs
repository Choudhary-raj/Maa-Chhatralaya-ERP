using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Infrastructure.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[CollectionDefinition("Background worker host tests", DisableParallelization = true)]
public sealed class BackgroundWorkerCollection;

[Collection("Background worker host tests")]
public sealed class BackgroundWorkerIntegrationTests : IDisposable
{
    private readonly Dictionary<string, string?> _originalEnvironment = new();

    public BackgroundWorkerIntegrationTests()
    {
        SetEnvironment("Jwt__Key", "IntegrationTestOnlySigningKey-NotForProduction-2026");
        SetEnvironment("Email__Provider", "Logging");
        SetEnvironment("ConnectionStrings__DefaultConnection",
            "Host=127.0.0.1;Port=1;Database=unused;Username=unused;Password=unused");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("true")]
    public async Task Enabled_workers_run_when_defaulted_or_explicitly_enabled(string? enabled)
    {
        SetEnvironment("BackgroundWorkers__Enabled", enabled);
        using var factory = new WorkerFactory(enabled);
        using var client = factory.CreateClient();

        var hostedServices = factory.Services.GetServices<IHostedService>().ToArray();
        Assert.Contains(hostedServices, service => service is FeeDueReminderWorker);
        Assert.Contains(hostedServices, service => service is PromiseToPayReminderWorker);
        await factory.FeeDue.Called.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await factory.PromiseToPay.Called.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void Disabled_workers_are_not_registered_or_executed()
    {
        SetEnvironment("BackgroundWorkers__Enabled", "false");
        using var factory = new WorkerFactory("false");
        using var client = factory.CreateClient();

        var hostedServices = factory.Services.GetServices<IHostedService>().ToArray();
        Assert.DoesNotContain(hostedServices, service => service is FeeDueReminderWorker);
        Assert.DoesNotContain(hostedServices, service => service is PromiseToPayReminderWorker);
        Assert.False(factory.FeeDue.Called.Task.IsCompleted);
        Assert.False(factory.PromiseToPay.Called.Task.IsCompleted);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Worker_failure_does_not_stop_the_host(
        bool feeDueFails,
        bool promiseToPayFails)
    {
        SetEnvironment("BackgroundWorkers__Enabled", "true");
        using var factory = new WorkerFactory(
            "true", feeDueFails, promiseToPayFails);
        using var client = factory.CreateClient();

        await Task.WhenAll(
            factory.FeeDue.Called.Task,
            factory.PromiseToPay.Called.Task).WaitAsync(
                TimeSpan.FromSeconds(10));
        await Task.Delay(100);

        using var live = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal("Healthy", await live.Content.ReadAsStringAsync());

        await AssertWorkerEventsAsync(factory.FeeDueLogger, nameof(FeeDueReminderWorker), feeDueFails);
        await AssertWorkerEventsAsync(factory.PromiseToPayLogger, nameof(PromiseToPayReminderWorker), promiseToPayFails);
    }

    private static async Task AssertWorkerEventsAsync<T>(
        CapturingLogger<T> logger,
        string workerName,
        bool failed)
    {
        var started = Assert.Single(logger.For(MonitoringEvents.WorkerStarted));
        Assert.Equal(workerName, started["WorkerName"]);

        var outcome = Assert.Single(await logger.WaitForAsync(
            MonitoringEvents.WorkerCompleted));
        Assert.Equal(workerName, outcome["WorkerName"]);
        Assert.IsType<long>(outcome["ElapsedMilliseconds"]);
        Assert.Equal(0, outcome["ProcessedCount"]);
        if (failed)
        {
            var failure = Assert.Single(await logger.WaitForAsync(
                MonitoringEvents.WorkerFailed));
            Assert.Equal(workerName, failure["WorkerName"]);
            Assert.Equal(1L, failure["TenantId"]);
            Assert.Equal(LogLevel.Error, failure.Level);
            Assert.IsType<InvalidOperationException>(failure.Exception);
        }
        else
        {
            Assert.Equal(LogLevel.Information, outcome.Level);
            Assert.Empty(logger.For(MonitoringEvents.WorkerFailed));
        }
    }

    private void SetEnvironment(string key, string? value)
    {
        _originalEnvironment.TryAdd(key, Environment.GetEnvironmentVariable(key));
        Environment.SetEnvironmentVariable(key, value);
    }

    public void Dispose()
    {
        foreach (var (key, value) in _originalEnvironment)
        {
            Environment.SetEnvironmentVariable(key, value);
        }
    }

    private sealed class WorkerFactory(
        string? enabled,
        bool feeDueFails = false,
        bool promiseToPayFails = false) : WebApplicationFactory<Program>
    {
        public FeeDueReminderStub FeeDue { get; } =
            new(feeDueFails);
        public PromiseToPayReminderStub PromiseToPay { get; } =
            new(promiseToPayFails);
        public CapturingLogger<FeeDueReminderWorker> FeeDueLogger { get; } = new();
        public CapturingLogger<PromiseToPayReminderWorker> PromiseToPayLogger { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["BackgroundWorkers:Enabled"] = enabled,
                    ["ConnectionStrings:DefaultConnection"] =
                        "Host=127.0.0.1;Port=1;Database=unused;Username=unused;Password=unused",
                    ["Jwt:Key"] = "IntegrationTestOnlySigningKey-NotForProduction-2026"
                }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ITenantRepository>();
                services.AddSingleton<ITenantRepository, TenantRepositoryStub>();
                services.RemoveAll<IFeeDueReminderService>();
                services.RemoveAll<IPromiseToPayReminderService>();
                services.AddSingleton<IFeeDueReminderService>(FeeDue);
                services.AddSingleton<IPromiseToPayReminderService>(PromiseToPay);
                services.AddSingleton<ILogger<FeeDueReminderWorker>>(FeeDueLogger);
                services.AddSingleton<ILogger<PromiseToPayReminderWorker>>(PromiseToPayLogger);
            });
        }
    }

    private sealed class TenantRepositoryStub : ITenantRepository
    {
        public Task<Tenant?> GetByIdAsync(long tenantId) =>
            Task.FromResult<Tenant?>(null);

        public Task<IEnumerable<Tenant>> GetAllAsync() =>
            Task.FromResult<IEnumerable<Tenant>>(Array.Empty<Tenant>());

        public Task<List<long>> GetActiveTenantIdsAsync() =>
            Task.FromResult(new List<long> { 1 });

        public Task AddAsync(Tenant tenant) =>
            Task.CompletedTask;

        public Task<bool> LockForPrimaryAdminAsync(long tenantId) =>
            Task.FromResult(false);

        public Task<List<AuditLog>> GetPrimaryAdminAuditAsync(long tenantId) =>
            Task.FromResult(new List<AuditLog>());

        public Task<long?> GetPrimaryAdminUserIdAsync(long tenantId) =>
            Task.FromResult<long?>(null);

        public Task SetPrimaryAdminUserIdAsync(long tenantId, long userId, DateTime nowUtc) =>
            Task.CompletedTask;
    }

    private sealed class FeeDueReminderStub(bool fails) : IFeeDueReminderService
    {
        public TaskCompletionSource Called { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<int> ProcessRemindersAsync()
        {
            Called.TrySetResult();
            return fails
                ? Task.FromException<int>(
                    new InvalidOperationException("Test fee reminder failure."))
                : Task.FromResult(0);
        }
    }

    private sealed class PromiseToPayReminderStub(bool fails) : IPromiseToPayReminderService
    {
        public TaskCompletionSource Called { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<int> ProcessRemindersAsync()
        {
            Called.TrySetResult();
            return fails
                ? Task.FromException<int>(
                    new InvalidOperationException("Test promise reminder failure."))
                : Task.FromResult(0);
        }
    }
}
