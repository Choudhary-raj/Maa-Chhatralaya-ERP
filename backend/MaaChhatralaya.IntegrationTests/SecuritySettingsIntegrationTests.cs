using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MaaChhatralaya.Application.DTOs.Auth;
using MaaChhatralaya.Application.DTOs.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class SecuritySettingsIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public SecuritySettingsIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Change_password_invalidates_sessions_and_requires_fresh_login()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var firstSession = await LoginAsync(
            factory,
            "admin-a",
            "SecuritySettingsTests/Change");
        using var secondSession = await LoginAsync(
            factory,
            "admin-a",
            "SecuritySettingsTests/Second");

        var response = await firstSession.Client.PostAsJsonAsync(
            "/api/security/change-password",
            new ChangePasswordRequest
            {
                CurrentPassword = TestDataSeeder.Password,
                NewPassword = "ChangedPassword123!"
            });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var oldAccessResponse = await firstSession.Client.GetAsync(
            "/api/security/profile");
        Assert.Equal(HttpStatusCode.Unauthorized, oldAccessResponse.StatusCode);

        var oldRefreshResponse = await firstSession.Client.PostAsJsonAsync(
            "/api/Auth/refresh",
            new RefreshTokenRequest
            {
                RefreshToken = firstSession.Login.RefreshToken
            });
        Assert.Equal(HttpStatusCode.Unauthorized, oldRefreshResponse.StatusCode);

        var otherSessionResponse = await secondSession.Client.GetAsync(
            "/api/security/profile");
        Assert.Equal(HttpStatusCode.Unauthorized, otherSessionResponse.StatusCode);

        using var newSession = await LoginAsync(
            factory,
            "admin-a",
            "SecuritySettingsTests/NewPassword",
            "ChangedPassword123!");
        var profileResponse = await newSession.Client.GetAsync(
            "/api/security/profile");
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);

        await using var context = _fixture.CreateDbContext();
        var user = await context.Users.SingleAsync(
            item => item.UserId == _fixture.Data.Users["admin-a"].UserId);
        var sessions = await context.UserSessions
            .Where(item => item.UserId == user.UserId)
            .ToListAsync();
        var audit = await context.AuditLogs.SingleAsync(
            item => item.UserId == user.UserId &&
                    item.ActionName == "PasswordChanged");

        Assert.NotNull(user.LastPasswordChangeUtc);
        var newSessionId = GetSessionId(newSession.Login.Token);
        Assert.All(
            sessions.Where(session => session.UserSessionId != newSessionId),
            session => Assert.NotNull(session.RevokedAtUtc));
        Assert.Null(sessions.Single(
            session => session.UserSessionId == newSessionId).RevokedAtUtc);
        Assert.Equal("Security", audit.ModuleName);
    }

    [Fact]
    public async Task Invalid_current_password_is_rejected_without_revoking_session()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var session = await LoginAsync(
            factory,
            "admin-a",
            "SecuritySettingsTests/InvalidCurrent");

        var response = await session.Client.PostAsJsonAsync(
            "/api/security/change-password",
            new ChangePasswordRequest
            {
                CurrentPassword = "IncorrectPassword123!",
                NewPassword = "ChangedPassword123!"
            });
        var profileResponse = await session.Client.GetAsync(
            "/api/security/profile");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);

        await using var context = _fixture.CreateDbContext();
        Assert.Empty(await context.AuditLogs
            .Where(item => item.ActionName == "PasswordChanged")
            .ToListAsync());
    }

    [Fact]
    public async Task Security_profile_and_session_list_show_only_current_users_sessions()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var firstSession = await LoginAsync(
            factory,
            "admin-a",
            "SecuritySettingsTests/SessionOne");
        using var secondSession = await LoginAsync(
            factory,
            "admin-a",
            "SecuritySettingsTests/SessionTwo");

        var profileResponse = await secondSession.Client.GetAsync(
            "/api/security/profile");
        var profile = await profileResponse.Content
            .ReadFromJsonAsync<SecurityProfileResponse>();
        var sessionsResponse = await secondSession.Client.GetAsync(
            "/api/security/sessions");
        var sessions = await sessionsResponse.Content
            .ReadFromJsonAsync<List<UserSessionResponse>>();

        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, sessionsResponse.StatusCode);
        Assert.NotNull(profile);
        Assert.Equal(2, profile.ActiveSessionCount);
        Assert.Equal(0, profile.FailedLoginAttempts);
        Assert.False(profile.AccountLocked);
        Assert.NotNull(profile.LastPasswordChangeUtc);
        Assert.DoesNotContain(
            "PasswordHash",
            await profileResponse.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(sessions);
        Assert.Equal(2, sessions.Count);
        Assert.Single(sessions, item => item.IsCurrent);
        Assert.All(sessions, item => Assert.NotNull(item.UserAgent));
        Assert.DoesNotContain(
            "PasswordHash",
            await sessionsResponse.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Revoking_one_session_does_not_revoke_another_users_session()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var firstSession = await LoginAsync(
            factory,
            "admin-a",
            "SecuritySettingsTests/RevokeOneA");
        using var secondSession = await LoginAsync(
            factory,
            "admin-a",
            "SecuritySettingsTests/RevokeOneB");
        using var tenantBSession = await LoginAsync(
            factory,
            "superadmin-b",
            "SecuritySettingsTests/RevokeOneTenantB");

        var sessionsResponse = await firstSession.Client.GetAsync(
            "/api/security/sessions");
        var sessions = await sessionsResponse.Content
            .ReadFromJsonAsync<List<UserSessionResponse>>();
        Assert.NotNull(sessions);

        var sessionToRevoke = Assert.Single(
            sessions,
            item => item.UserAgent == "SecuritySettingsTests/RevokeOneB");
        var revokeResponse = await firstSession.Client.DeleteAsync(
            $"/api/security/sessions/{sessionToRevoke.UserSessionId}");
        var revokedAccessResponse = await secondSession.Client.GetAsync(
            "/api/security/profile");
        var revokedRefreshResponse =
            await secondSession.Client.PostAsJsonAsync(
                "/api/Auth/refresh",
                new RefreshTokenRequest
                {
                    RefreshToken = secondSession.Login.RefreshToken
                });
        var currentAccessResponse = await firstSession.Client.GetAsync(
            "/api/security/profile");
        var otherTenantResponse = await tenantBSession.Client.GetAsync(
            "/api/security/profile");

        Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            revokedAccessResponse.StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            revokedRefreshResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, currentAccessResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, otherTenantResponse.StatusCode);

        await using var context = _fixture.CreateDbContext();
        Assert.True(await context.AuditLogs.AnyAsync(
            item => item.ActionName == "SessionRevoked" &&
                    item.EntityId == sessionToRevoke.UserSessionId));
    }

    [Fact]
    public async Task Revoking_all_other_sessions_preserves_current_session()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var currentSession = await LoginAsync(
            factory,
            "admin-a",
            "SecuritySettingsTests/RevokeAllCurrent");
        using var otherSession = await LoginAsync(
            factory,
            "admin-a",
            "SecuritySettingsTests/RevokeAllOther");

        var response = await currentSession.Client.PostAsync(
            "/api/security/revoke-all-sessions",
            content: null);
        var currentProfileResponse = await currentSession.Client.GetAsync(
            "/api/security/profile");
        var otherProfileResponse = await otherSession.Client.GetAsync(
            "/api/security/profile");
        var currentRefreshResponse = await currentSession.Client.PostAsJsonAsync(
            "/api/Auth/refresh",
            new RefreshTokenRequest
            {
                RefreshToken = currentSession.Login.RefreshToken
            });
        var otherRefreshResponse = await otherSession.Client.PostAsJsonAsync(
            "/api/Auth/refresh",
            new RefreshTokenRequest
            {
                RefreshToken = otherSession.Login.RefreshToken
            });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, currentProfileResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, otherProfileResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, currentRefreshResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, otherRefreshResponse.StatusCode);

        await using var context = _fixture.CreateDbContext();
        Assert.True(await context.AuditLogs.AnyAsync(
            item => item.ActionName == "AllSessionsRevoked" &&
                    item.UserId == _fixture.Data.Users["admin-a"].UserId));
    }

    [Fact]
    public async Task Session_endpoints_reject_a_session_owned_by_another_user()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var adminSession = await LoginAsync(
            factory,
            "admin-a",
            "SecuritySettingsTests/TenantA");
        using var tenantBSession = await LoginAsync(
            factory,
            "superadmin-b",
            "SecuritySettingsTests/TenantB");

        var tenantBSessionList = await tenantBSession.Client.GetAsync(
            "/api/security/sessions");
        var sessions = await tenantBSessionList.Content
            .ReadFromJsonAsync<List<UserSessionResponse>>();
        var otherUserSessionId = Assert.Single(sessions!).UserSessionId;

        var response = await adminSession.Client.DeleteAsync(
            $"/api/security/sessions/{otherUserSessionId}");
        var tenantBStillActive = await tenantBSession.Client.GetAsync(
            "/api/security/profile");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, tenantBStillActive.StatusCode);
    }

    private static async Task<AuthenticatedSession> LoginAsync(
        ApiFactory factory,
        string username,
        string userAgent,
        string password = TestDataSeeder.Password)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        var response = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest
            {
                Username = username,
                Password = password
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.Token);

        var accessToken = new JwtSecurityTokenHandler()
            .ReadJwtToken(login.Token);
        Assert.Contains(
            accessToken.Claims,
            claim => claim.Type == "sessionId" &&
                     long.TryParse(claim.Value, out var sessionId) &&
                     sessionId > 0);

        return new AuthenticatedSession(client, login);
    }

    private static long GetSessionId(string accessToken)
    {
        var token = new JwtSecurityTokenHandler()
            .ReadJwtToken(accessToken);
        var claim = Assert.Single(
            token.Claims,
            item => item.Type == "sessionId");
        return long.Parse(claim.Value);
    }

    private sealed class AuthenticatedSession(
        HttpClient client,
        LoginResponse login) : IDisposable
    {
        public HttpClient Client { get; } = client;

        public LoginResponse Login { get; } = login;

        public void Dispose()
        {
            Client.Dispose();
        }
    }
}
