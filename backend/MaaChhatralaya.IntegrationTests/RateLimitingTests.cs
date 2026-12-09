using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.Application.DTOs.Auth;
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

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            limitedResponse.StatusCode);

        var unrelatedResponse =
            await client.GetAsync("/api/FeeStructure");
        Assert.Equal(HttpStatusCode.Unauthorized, unrelatedResponse.StatusCode);
    }
}
