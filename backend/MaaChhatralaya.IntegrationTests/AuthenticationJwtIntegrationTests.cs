using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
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
        Assert.True(long.TryParse(
            token.Claims.Single(claim => claim.Type == "sessionId").Value,
            out var sessionId) && sessionId > 0);
        Assert.True(token.ValidTo > DateTime.UtcNow);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("9223372036854775808")]
    public async Task Signed_tokens_without_a_positive_session_claim_are_rejected(
        string? sessionId)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["accountant-a"]);
        Assert.Equal(HttpStatusCode.OK,
            (await client.GetAsync("/api/security/profile")).StatusCode);

        var originalToken = client.DefaultRequestHeaders.Authorization!.Parameter!;
        var originalSessionId = new JwtSecurityTokenHandler().ReadJwtToken(originalToken)
            .Claims.Single(claim => claim.Type == "sessionId").Value;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            ReplaceSessionClaim(factory, originalToken, originalSessionId));
        Assert.Equal(HttpStatusCode.OK,
            (await client.GetAsync("/api/security/profile")).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            ReplaceSessionClaim(factory, originalToken, sessionId));

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/security/profile")).StatusCode);
    }

    [Theory]
    [InlineData("same-tenant")]
    [InlineData("other-tenant")]
    [InlineData("missing")]
    public async Task Foreign_or_nonexistent_sessions_are_rejected(string sessionOwner)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["accountant-a"]);
        using var otherClient = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users[sessionOwner == "other-tenant" ? "superadmin-b" : "admin-a"]);
        Assert.Equal(HttpStatusCode.OK,
            (await client.GetAsync("/api/security/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await otherClient.GetAsync("/api/security/profile")).StatusCode);

        var originalToken = client.DefaultRequestHeaders.Authorization!.Parameter!;
        var otherToken = new JwtSecurityTokenHandler().ReadJwtToken(
            otherClient.DefaultRequestHeaders.Authorization!.Parameter!);
        var originalSessionId = new JwtSecurityTokenHandler().ReadJwtToken(originalToken)
            .Claims.Single(claim => claim.Type == "sessionId").Value;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            ReplaceSessionClaim(factory, originalToken, originalSessionId));
        Assert.Equal(HttpStatusCode.OK,
            (await client.GetAsync("/api/security/profile")).StatusCode);
        var sessionId = sessionOwner == "missing"
            ? long.MaxValue.ToString()
            : otherToken.Claims.Single(claim => claim.Type == "sessionId").Value;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            ReplaceSessionClaim(factory, originalToken, sessionId));

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/security/profile")).StatusCode);
    }

    [Theory]
    [InlineData("session")]
    [InlineData("refresh-token")]
    [InlineData("expired-refresh-token")]
    public async Task Inactive_sessions_are_rejected(string inactivePart)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["accountant-a"]);
        Assert.Equal(HttpStatusCode.OK,
            (await client.GetAsync("/api/security/profile")).StatusCode);

        var accessToken = new JwtSecurityTokenHandler().ReadJwtToken(
            client.DefaultRequestHeaders.Authorization!.Parameter!);
        var sessionId = long.Parse(
            accessToken.Claims.Single(claim => claim.Type == "sessionId").Value);
        await using (var context = _fixture.CreateDbContext())
        {
            var session = await context.UserSessions.SingleAsync(
                item => item.UserSessionId == sessionId);
            var refreshToken = await context.RefreshTokens.SingleAsync(
                item => item.RefreshTokenId == session.RefreshTokenId);
            if (inactivePart == "session")
            {
                session.RevokedAtUtc = DateTime.UtcNow;
            }
            else if (inactivePart == "refresh-token")
            {
                refreshToken.RevokedAtUtc = DateTime.UtcNow;
            }
            else
            {
                refreshToken.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);
            }

            await context.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/security/profile")).StatusCode);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void Jwt_generators_reject_nonpositive_session_ids(long sessionId)
    {
        var options = Options.Create(new JwtSettings());
        var user = new MaaChhatralaya.Domain.Entities.User();
        IJwtTokenService application =
            new MaaChhatralaya.Application.Services.JwtTokenService(options);
        IJwtTokenService infrastructure =
            new MaaChhatralaya.Infrastructure.Services.JwtTokenService(options);

        Assert.Throws<InvalidOperationException>(() => application.GenerateToken(user, sessionId));
        Assert.Throws<InvalidOperationException>(() => infrastructure.GenerateToken(user, sessionId));
    }

    [Fact]
    public async Task Jwt_generators_include_the_required_session_id()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        var options = factory.Services.GetRequiredService<IOptions<JwtSettings>>();
        var user = _fixture.Data.Users["accountant-a"];
        IJwtTokenService[] generators =
        [
            new MaaChhatralaya.Application.Services.JwtTokenService(options),
            new MaaChhatralaya.Infrastructure.Services.JwtTokenService(options)
        ];

        foreach (var generator in generators)
        {
            var token = new JwtSecurityTokenHandler().ReadJwtToken(
                generator.GenerateToken(user, 42));
            Assert.Equal("42", token.Claims.Single(claim => claim.Type == "sessionId").Value);
        }
    }

    [Fact]
    public async Task Login_and_refresh_work_without_a_stale_bearer_header()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var existing = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["accountant-a"]);
        var legacyToken = ReplaceSessionClaim(
            factory,
            existing.DefaultRequestHeaders.Authorization!.Parameter!,
            null);
        using var client = factory.CreateClient();
        var request = new LoginRequest
        {
            Username = "accountant-a",
            Password = TestDataSeeder.Password
        };
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", legacyToken);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/Auth/login", request)).StatusCode);

        client.DefaultRequestHeaders.Authorization = null;
        var loginResponse = await client.PostAsJsonAsync("/api/Auth/login", request);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        var refreshRequest = new RefreshTokenRequest { RefreshToken = login.RefreshToken };

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", legacyToken);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/Auth/refresh", refreshRequest)).StatusCode);
        client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync("/api/Auth/refresh", refreshRequest)).StatusCode);
    }

    private static string ReplaceSessionClaim(
        ApiFactory factory,
        string token,
        string? sessionId)
    {
        var original = new JwtSecurityTokenHandler().ReadJwtToken(token);
        var claims = original.Claims
            .Where(claim => claim.Type != "sessionId" &&
                            claim.Type != JwtRegisteredClaimNames.Iss &&
                            claim.Type != JwtRegisteredClaimNames.Aud &&
                            claim.Type != JwtRegisteredClaimNames.Exp &&
                            claim.Type != JwtRegisteredClaimNames.Nbf &&
                            claim.Type != JwtRegisteredClaimNames.Iat)
            .ToList();
        if (sessionId is not null)
        {
            claims.Add(new Claim("sessionId", sessionId));
        }

        var settings = factory.Services
            .GetRequiredService<IOptions<JwtSettings>>().Value;
        var replacement = new JwtSecurityToken(
            issuer: original.Issuer,
            audience: original.Audiences.Single(),
            claims: claims,
            expires: original.ValidTo,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)),
                SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(replacement);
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
