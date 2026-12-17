using System.IdentityModel.Tokens.Jwt;
using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using MaaChhatralaya.Application.DTOs;
using MaaChhatralaya.Application.DTOs.Auth;
using MaaChhatralaya.Application.DTOs.Security;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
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

        using var anonymous = factory.CreateClient();
        var oldRefreshResponse = await anonymous.PostAsJsonAsync(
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
        using var anonymous = factory.CreateClient();
        var revokedRefreshResponse =
            await anonymous.PostAsJsonAsync(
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
        using var anonymous = factory.CreateClient();
        var currentRefreshResponse = await anonymous.PostAsJsonAsync(
            "/api/Auth/refresh",
            new RefreshTokenRequest
            {
                RefreshToken = currentSession.Login.RefreshToken
            });
        var otherRefreshResponse = await anonymous.PostAsJsonAsync(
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

    [Theory]
    [InlineData("student-a", "admin-a")]
    [InlineData("admin-a", "student-a")]
    public async Task Role_change_revokes_all_target_sessions_and_preserves_other_users(
        string targetUsername,
        string newRoleUsername)
    {
        await _fixture.ResetAndSeedAsync();
        if (targetUsername == "admin-a")
        {
            await using var setup = _fixture.CreateDbContext();
            var admin = _fixture.Data.Users["admin-a"];
            setup.Users.Add(new User
            {
                TenantId = admin.TenantId,
                RoleId = admin.RoleId,
                Username = "second-role-change-admin",
                FullName = "Second Admin",
                PasswordHash = admin.PasswordHash,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
            await setup.SaveChangesAsync();
        }
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var actor = await LoginAsync(factory, "superadmin-a", "RoleChange/Actor");
        using var first = await LoginAsync(factory, targetUsername, "RoleChange/First");
        using var second = await LoginAsync(factory, targetUsername, "RoleChange/Second");
        using var otherTenant = await LoginAsync(factory, "superadmin-b", "RoleChange/Other");
        using var anonymous = factory.CreateClient();

        var target = _fixture.Data.Users[targetUsername];
        var newRole = _fixture.Data.Users[newRoleUsername];
        var change = await actor.Client.PutAsJsonAsync(
            "/api/User/assign-role",
            new AssignRoleDto { UserId = target.UserId, RoleId = newRole.RoleId });

        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await first.Client.GetAsync("/api/security/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await second.Client.GetAsync("/api/security/profile")).StatusCode);
        foreach (var token in new[] { first.Login.RefreshToken, second.Login.RefreshToken })
        {
            var response = await anonymous.PostAsJsonAsync(
                "/api/Auth/refresh",
                new RefreshTokenRequest { RefreshToken = token });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK,
            (await actor.Client.GetAsync("/api/security/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await otherTenant.Client.GetAsync("/api/security/profile")).StatusCode);

        await using (var context = _fixture.CreateDbContext())
        {
            var storedUser = await context.Users.SingleAsync(user => user.UserId == target.UserId);
            Assert.Equal(newRole.RoleId, storedUser.RoleId);
            var sessions = await context.UserSessions
                .Where(session => session.UserId == target.UserId)
                .ToListAsync();
            var tokens = await context.RefreshTokens
                .Where(token => token.UserId == target.UserId)
                .ToListAsync();
            Assert.Equal(2, sessions.Count);
            Assert.Equal(2, tokens.Count);
            Assert.All(sessions, session => Assert.NotNull(session.RevokedAtUtc));
            Assert.All(tokens, token => Assert.NotNull(token.RevokedAtUtc));
        }

        using var fresh = await LoginAsync(factory, targetUsername, "RoleChange/Fresh");
        Assert.Equal(newRole.RoleId, fresh.Login.RoleId);
        Assert.NotNull(newRole.Role);
        var accessToken = new JwtSecurityTokenHandler().ReadJwtToken(fresh.Login.Token);
        Assert.Contains(accessToken.Claims, claim =>
            (claim.Type == "role" || claim.Type == ClaimTypes.Role) &&
            claim.Value == newRole.Role.RoleCode);
        Assert.Equal(HttpStatusCode.OK,
            (await fresh.Client.GetAsync("/api/security/profile")).StatusCode);
    }

    [Fact]
    public async Task Assigning_same_role_keeps_existing_sessions_active()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var actor = await LoginAsync(factory, "superadmin-a", "SameRole/Actor");
        using var target = await LoginAsync(factory, "accountant-a", "SameRole/Target");
        using var anonymous = factory.CreateClient();
        var user = _fixture.Data.Users["accountant-a"];

        var change = await actor.Client.PutAsJsonAsync(
            "/api/User/assign-role",
            new AssignRoleDto { UserId = user.UserId, RoleId = user.RoleId });

        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await target.Client.GetAsync("/api/security/profile")).StatusCode);
        var refresh = await anonymous.PostAsJsonAsync(
            "/api/Auth/refresh",
            new RefreshTokenRequest { RefreshToken = target.Login.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
    }

    [Fact]
    public async Task Self_demotion_revokes_the_acting_session()
    {
        await _fixture.ResetAndSeedAsync();
        // The last active SUPER_ADMIN cannot demote itself, so keep a second one.
        await using (var setup = _fixture.CreateDbContext())
        {
            var actorUser = _fixture.Data.Users["superadmin-a"];
            setup.Users.Add(new User
            {
                TenantId = actorUser.TenantId, RoleId = actorUser.RoleId, Username = "second-superadmin-a",
                FullName = "Second Super Admin", PasswordHash = actorUser.PasswordHash,
                IsActive = true, CreatedAt = DateTime.UtcNow
            });
            await setup.SaveChangesAsync();
        }
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var actor = await LoginAsync(factory, "superadmin-a", "SelfDemotion/Actor");
        using var anonymous = factory.CreateClient();
        var user = _fixture.Data.Users["superadmin-a"];
        var newRole = _fixture.Data.Users["admin-a"].RoleId;

        var change = await actor.Client.PutAsJsonAsync(
            "/api/User/assign-role",
            new AssignRoleDto { UserId = user.UserId, RoleId = newRole });

        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await actor.Client.GetAsync("/api/security/profile")).StatusCode);
        var refresh = await anonymous.PostAsJsonAsync(
            "/api/Auth/refresh",
            new RefreshTokenRequest { RefreshToken = actor.Login.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        using var fresh = await LoginAsync(factory, "superadmin-a", "SelfDemotion/Fresh");
        Assert.Equal(newRole, fresh.Login.RoleId);
    }

    [Fact]
    public async Task Role_change_failure_rolls_back_role_and_revocations()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var target = await LoginAsync(factory, "accountant-a", "RoleRollback/Target");
        var user = _fixture.Data.Users["accountant-a"];
        var options = new DbContextOptionsBuilder<HostelDbContext>()
            .UseNpgsql(_fixture.ConnectionString)
            .AddInterceptors(new FailSessionRevocationInterceptor())
            .Options;

        await using (var context = new HostelDbContext(options))
        {
            var repository = new UserRepository(context);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repository.AssignRoleAsync(user.UserId, _fixture.Data.Users["warden-a"].RoleId));
        }

        await using var verify = _fixture.CreateDbContext();
        Assert.Equal(user.RoleId, (await verify.Users.SingleAsync(
            item => item.UserId == user.UserId)).RoleId);
        Assert.Null((await verify.RefreshTokens.SingleAsync(
            token => token.UserId == user.UserId)).RevokedAtUtc);
        Assert.Null((await verify.UserSessions.SingleAsync(
            session => session.UserId == user.UserId)).RevokedAtUtc);
        Assert.Equal(HttpStatusCode.OK,
            (await target.Client.GetAsync("/api/security/profile")).StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Stale_user_write_does_not_restore_previous_role(bool deactivate)
    {
        await _fixture.ResetAndSeedAsync();
        var target = _fixture.Data.Users["accountant-a"];
        var newRole = _fixture.Data.Users["warden-a"].RoleId;
        await using var staleContext = _fixture.CreateDbContext();
        var staleUser = await staleContext.Users.SingleAsync(user => user.UserId == target.UserId);

        await using (var roleContext = _fixture.CreateDbContext())
        {
            await new UserRepository(roleContext).AssignRoleAsync(target.UserId, newRole);
        }

        var staleRepository = new UserRepository(staleContext);
        if (deactivate)
        {
            await staleRepository.DeactivateAsync(staleUser);
        }
        else
        {
            staleUser.FullName = "Updated Name";
            staleUser.Email = "updated@example.test";
            staleUser.Phone = "1234567890";
            await staleRepository.UpdateAsync(staleUser);
        }

        await using var verify = _fixture.CreateDbContext();
        var stored = await verify.Users.SingleAsync(user => user.UserId == target.UserId);
        Assert.Equal(newRole, stored.RoleId);
        if (deactivate)
        {
            Assert.False(stored.IsActive);
        }
        else
        {
            Assert.Equal("Updated Name", stored.FullName);
            Assert.Equal("updated@example.test", stored.Email);
            Assert.Equal("1234567890", stored.Phone);
        }
    }

    private sealed class FailSessionRevocationInterceptor : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("UPDATE user_sessions", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Injected session revocation failure.");
            }

            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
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
