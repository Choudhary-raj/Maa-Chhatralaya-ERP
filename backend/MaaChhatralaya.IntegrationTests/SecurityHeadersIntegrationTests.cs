using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class SecurityHeadersIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public SecurityHeadersIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Https_responses_include_all_security_headers()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://security-test.example")
            });

        using var response = await client.GetAsync("/swagger/index.html");

        Assert.True(response.IsSuccessStatusCode);
        Assert.True(
            response.Headers.TryGetValues(
                "Strict-Transport-Security",
                out var strictTransportSecurity),
            $"HSTS missing for {response.RequestMessage?.RequestUri}; headers: {response.Headers}");
        Assert.Contains(
            "max-age=31536000",
            strictTransportSecurity.Single());
        Assert.Equal(
            "nosniff",
            response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(
            "DENY",
            response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal(
            "strict-origin-when-cross-origin",
            response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal(
            "camera=(), geolocation=(), microphone=()",
            response.Headers.GetValues("Permissions-Policy").Single());

        var contentSecurityPolicy =
            response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("script-src 'self' 'unsafe-inline'", contentSecurityPolicy);
        Assert.Contains("style-src 'self' 'unsafe-inline'", contentSecurityPolicy);
        Assert.Contains("frame-ancestors 'none'", contentSecurityPolicy);
    }
}
