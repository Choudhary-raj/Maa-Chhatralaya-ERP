using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using MaaChhatralaya.Application.DTOs.Auth;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class AuthenticationJwtIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public AuthenticationJwtIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Login_issues_token_with_database_role_and_tenant_claims()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest
            {
                Username = "accountant-a",
                Password = TestDataSeeder.Password
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login.Token));

        var token = new JwtSecurityTokenHandler()
            .ReadJwtToken(login.Token);

        Assert.Equal("MaaChhatralaya.IntegrationTests", token.Issuer);
        Assert.Contains(
            "MaaChhatralaya.IntegrationTests",
            token.Audiences);
        Assert.Equal(
            _fixture.Data.TenantA.TenantId.ToString(),
            token.Claims.Single(claim => claim.Type == "tenantId").Value);
        Assert.Contains(
            token.Claims,
            claim =>
                (claim.Type == "role" ||
                 claim.Type == ClaimTypes.Role) &&
                claim.Value == "ACCOUNTANT");
        Assert.True(token.ValidTo > DateTime.UtcNow);
    }

    [Fact]
    public async Task Protected_endpoint_rejects_missing_or_invalid_bearer_token()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var anonymousClient = factory.CreateClient();

        var anonymousResponse =
            await anonymousClient.GetAsync("/api/FeeStructure");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        using var invalidClient = factory.CreateClient();
        invalidClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                "not.a.valid.jwt");

        var invalidResponse =
            await invalidClient.GetAsync("/api/FeeStructure");

        Assert.Equal(HttpStatusCode.Unauthorized, invalidResponse.StatusCode);
    }

    [Fact]
    public async Task Login_rejects_unknown_username_with_unauthorized()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest
            {
                Username = "unknown-integration-user",
                Password = TestDataSeeder.Password
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Swagger_document_contains_bearer_security_scheme()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.Content.ReadAsStringAsync();
        Assert.Contains("Bearer", document, StringComparison.Ordinal);
    }
}
