using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.API.HealthChecks;
using MaaChhatralaya.API.Middlewares;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.Auth;
using MaaChhatralaya.Application.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

public sealed class MonitoringUnavailableDatabaseTests
{
    private const string UnavailableConnectionString =
        "Host=127.0.0.1;Port=1;Database=unused;Username=unused;Password=unused;Timeout=1";

    [Fact]
    public async Task Failed_requests_and_rate_limit_rejections_are_logged_with_final_status()
    {
        var requestLogger = new CapturingLogger<RequestLoggingMiddleware>();
        var exceptionLogger = new CapturingLogger<ExceptionMiddleware>();
        var programLogger = new CapturingLogger<Program>();
        using var factory = new ApiFactory(UnavailableConnectionString);
        using var configured = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<ILogger<RequestLoggingMiddleware>>(requestLogger);
                services.AddSingleton<ILogger<ExceptionMiddleware>>(exceptionLogger);
                services.AddSingleton<ILogger<Program>>(programLogger);
            }));
        using var client = configured.CreateClient();
        var login = new LoginRequest { Username = "monitoring-user", Password = "Secret-Password-1!" };

        using var failed = await client.PostAsJsonAsync("/api/Auth/login", login);
        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        using var error = JsonDocument.Parse(await failed.Content.ReadAsStringAsync());
        var traceId = error.RootElement.GetProperty("TraceId").GetString();

        var failedRequest = Assert.Single(await requestLogger.WaitForAsync(MonitoringEvents.HttpRequestCompleted));
        Assert.Equal(LogLevel.Error, failedRequest.Level);
        Assert.Equal(500, failedRequest["StatusCode"]);
        Assert.Equal("/api/Auth/login", failedRequest["Path"]);
        Assert.Equal(traceId, failedRequest["TraceId"]);
        var exception = Assert.Single(exceptionLogger.For(MonitoringEvents.UnhandledException));
        Assert.Equal(traceId, exception["TraceId"]);

        HttpResponseMessage? rejected = null;
        for (var attempt = 0; attempt < 10 && rejected is null; attempt++)
        {
            var response = await client.PostAsJsonAsync("/api/Auth/login", login);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                rejected = response;
            }
            else
            {
                response.Dispose();
            }
        }

        using (rejected)
        {
            Assert.NotNull(rejected);
        }

        var rateLimited = Assert.Single(programLogger.For(MonitoringEvents.RateLimitRejected));
        Assert.Equal(LogLevel.Warning, rateLimited.Level);
        Assert.Equal("LoginRateLimit", rateLimited["Policy"]);
        Assert.Equal("/api/Auth/login", rateLimited["Path"]);
        Assert.Single(await requestLogger.WaitForAsync(MonitoringEvents.HttpRequestCompleted,
            entry => Equals(entry["StatusCode"], 429) && entry.Level == LogLevel.Information));

        var allLogs = requestLogger.Entries.Concat(exceptionLogger.Entries).Concat(programLogger.Entries)
            .Select(entry => entry.Message + string.Join("|", entry.Properties.Values));
        Assert.DoesNotContain(allLogs, text => text.Contains(login.Password) || text.Contains(login.Username));
    }

    [Fact]
    public async Task Database_readiness_failure_emits_monitoring_event()
    {
        var healthLogger = new CapturingLogger<DatabaseHealthCheck>();
        using var factory = new ApiFactory(UnavailableConnectionString);
        using var configured = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<ILogger<DatabaseHealthCheck>>(healthLogger)));
        using var client = configured.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://health-test.example"),
            AllowAutoRedirect = false
        });

        using var ready = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        var unhealthy = Assert.Single(healthLogger.For(MonitoringEvents.DatabaseUnhealthy));
        Assert.Equal(LogLevel.Warning, unhealthy.Level);
        Assert.Equal("ConnectionFailed", unhealthy["Reason"]);
    }
}

[Collection(PostgresCollection.CollectionName)]
public sealed class SecurityMonitoringIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public SecurityMonitoringIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Failed_logins_and_lockout_emit_security_events_without_credentials()
    {
        await _fixture.ResetAndSeedAsync();
        var user = _fixture.Data.Users["admin-a"];
        const string wrongPassword = "Monitoring-Wrong-Password-1!";

        var firstLogger = new CapturingLogger<UserService>();
        using (var parent = new ApiFactory(_fixture.ConnectionString))
        using (var factory = WithLogger(parent, firstLogger))
        using (var client = factory.CreateClient())
        {
            for (var attempt = 0; attempt < 5; attempt++)
            {
                using var response = await client.PostAsJsonAsync("/api/Auth/login",
                    new LoginRequest { Username = "admin-a", Password = wrongPassword });
                Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            }
        }

        var failures = firstLogger.For(MonitoringEvents.LoginFailed);
        Assert.Equal(5, failures.Count);
        Assert.All(failures, entry =>
        {
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal("InvalidPassword", entry["Reason"]);
            Assert.Equal(user.UserId, entry["UserId"]);
            Assert.Equal(user.TenantId, entry["TenantId"]);
        });
        var lockout = Assert.Single(firstLogger.For(MonitoringEvents.AccountLockedOut));
        Assert.Equal(user.UserId, lockout["UserId"]);
        Assert.Equal(user.TenantId, lockout["TenantId"]);

        var secondLogger = new CapturingLogger<UserService>();
        using (var parent = new ApiFactory(_fixture.ConnectionString))
        using (var factory = WithLogger(parent, secondLogger))
        using (var client = factory.CreateClient())
        {
            using var locked = await client.PostAsJsonAsync("/api/Auth/login",
                new LoginRequest { Username = "admin-a", Password = TestDataSeeder.Password });
            Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
            using var unknown = await client.PostAsJsonAsync("/api/Auth/login",
                new LoginRequest { Username = "monitoring-unknown-user", Password = wrongPassword });
            Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        }

        Assert.Equal(
            new object?[] { "LockedOut", "UnknownUser" },
            secondLogger.For(MonitoringEvents.LoginFailed).Select(entry => entry["Reason"]).ToArray());
        Assert.Empty(secondLogger.For(MonitoringEvents.AccountLockedOut));

        var allLogs = firstLogger.Entries.Concat(secondLogger.Entries)
            .Select(entry => entry.Message + string.Join("|", entry.Properties.Values));
        Assert.DoesNotContain(allLogs, text =>
            text.Contains("admin-a") ||
            text.Contains("monitoring-unknown-user") ||
            text.Contains(wrongPassword) ||
            text.Contains(TestDataSeeder.Password));
    }

    private static WebApplicationFactory<Program> WithLogger(
        ApiFactory factory,
        CapturingLogger<UserService> logger) =>
        factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<ILogger<UserService>>(logger)));
}
