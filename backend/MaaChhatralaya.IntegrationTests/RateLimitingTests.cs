using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.DTOs.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class RateLimitingTests
{
    private readonly PostgresFixture _fixture;

    public RateLimitingTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Login_allows_five_requests_then_returns_too_many_requests()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/Auth/login",
                new LoginRequest
                {
                    Username = "unknown-rate-limit-user",
                    Password = "WrongPassword!"
                });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        var limitedResponse = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest
            {
                Username = "unknown-rate-limit-user",
                Password = "WrongPassword!"
            });

        await RateLimitAssertions.AssertRateLimitedAsync(limitedResponse, 60);

        var unrelatedResponse =
            await client.GetAsync("/api/FeeStructure");
        Assert.Equal(HttpStatusCode.Unauthorized, unrelatedResponse.StatusCode);
    }
}

public sealed class RefreshRateLimitingTests
{
    private const string UnusedConnectionString =
        "Host=127.0.0.1;Port=1;Database=unused;Username=unused;Password=unused";

    [Fact]
    public void Factories_use_their_own_startup_connection()
    {
        var secondConnection = UnusedConnectionString.Replace("Port=1;", "Port=2;");
        using var first = new ApiFactory(UnusedConnectionString);
        using var second = new ApiFactory(secondConnection);
        using var derived = first.WithWebHostBuilder(_ => { });

        Assert.Equal(UnusedConnectionString,
            first.Services.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection"));
        Assert.Equal(secondConnection,
            second.Services.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection"));
        Assert.Equal(UnusedConnectionString,
            derived.Services.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection"));
    }

    [Fact]
    public async Task Refresh_allows_ten_requests_then_returns_structured_rate_limit_response()
    {
        using var factory = new ApiFactory(UnusedConnectionString);
        using var client = factory.CreateClient();
        var request = new RefreshTokenRequest { RefreshToken = new string('x', 257) };

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var response = await client.PostAsJsonAsync("/api/Auth/refresh", request);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        var limitedResponse = await client.PostAsJsonAsync("/api/Auth/refresh", request);
        await RateLimitAssertions.AssertRateLimitedAsync(limitedResponse, 60);

        var loginResponse = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new { Username = (string?)null, Password = "WrongPassword!" });
        Assert.Equal(HttpStatusCode.BadRequest, loginResponse.StatusCode);
    }

    [Fact]
    public async Task Refresh_uses_configured_limit()
    {
        using var factory = new ApiFactory(UnusedConnectionString);
        using var configuredFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RateLimiting:Refresh:PermitLimit"] = "2",
                    ["RateLimiting:Refresh:WindowSeconds"] = "120"
                })));
        using var client = configuredFactory.CreateClient();
        var request = new RefreshTokenRequest { RefreshToken = new string('x', 257) };

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var response = await client.PostAsJsonAsync("/api/Auth/refresh", request);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        var limitedResponse = await client.PostAsJsonAsync("/api/Auth/refresh", request);
        await RateLimitAssertions.AssertRateLimitedAsync(limitedResponse, 120);
        Assert.True(limitedResponse.Headers.RetryAfter!.Delta!.Value.TotalSeconds > 60);
    }

    [Fact]
    public async Task Login_and_password_reset_keep_separate_five_request_limits()
    {
        using var factory = new ApiFactory(UnusedConnectionString);
        using var client = factory.CreateClient();
        var invalidLogin = new { Username = (string?)null, Password = "WrongPassword!" };
        var invalidReset = new { UsernameOrEmail = (string?)null };

        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.Equal(
                HttpStatusCode.BadRequest,
                (await client.PostAsJsonAsync("/api/Auth/login", invalidLogin)).StatusCode);
            Assert.Equal(
                HttpStatusCode.BadRequest,
                (await client.PostAsJsonAsync("/api/Auth/forgot-password", invalidReset)).StatusCode);
        }

        await RateLimitAssertions.AssertRateLimitedAsync(
            await client.PostAsJsonAsync("/api/Auth/login", invalidLogin), 60);
        await RateLimitAssertions.AssertRateLimitedAsync(
            await client.PostAsJsonAsync("/api/Auth/forgot-password", invalidReset), 60);
    }
}

internal static class RateLimitAssertions
{
    public static async Task AssertRateLimitedAsync(
        HttpResponseMessage response,
        int maxRetryAfterSeconds)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(response.Headers.RetryAfter?.Delta);
        Assert.InRange(
            response.Headers.RetryAfter!.Delta!.Value.TotalSeconds,
            1,
            maxRetryAfterSeconds);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var error = json.RootElement;
        Assert.False(error.GetProperty("Success").GetBoolean());
        Assert.Equal("RATE_LIMIT_EXCEEDED", error.GetProperty("ErrorCode").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("Message").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("TraceId").GetString()));
    }
}
