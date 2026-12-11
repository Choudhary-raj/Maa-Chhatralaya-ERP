using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

public sealed class HealthCheckUnavailableDatabaseTests
{
    private const string UnavailableConnectionString =
        "Host=127.0.0.1;Port=1;Database=unused;Username=unused;Password=unused;Timeout=1";

    [Fact]
    public async Task Liveness_succeeds_and_readiness_fails_when_database_is_unavailable()
    {
        using var factory = new ApiFactory(UnavailableConnectionString);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://health-test.example"),
            AllowAutoRedirect = false
        });

        using var live = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal("Healthy", await live.Content.ReadAsStringAsync());

        using var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal("Unhealthy", await ready.Content.ReadAsStringAsync());

        using var protectedResponse = await client.GetAsync("/api/Hostel");
        Assert.Equal(HttpStatusCode.Unauthorized, protectedResponse.StatusCode);
    }
}

[Collection(PostgresCollection.CollectionName)]
public sealed class HealthCheckIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public HealthCheckIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Readiness_succeeds_anonymously_when_postgresql_is_available()
    {
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://health-test.example"),
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
