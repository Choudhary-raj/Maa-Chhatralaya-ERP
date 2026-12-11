using System.IdentityModel.Tokens.Jwt;
using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using MaaChhatralaya.Application.DTOs;
using MaaChhatralaya.Application.DTOs.Auth;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class RefreshTokenIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public RefreshTokenIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Login_issues_refresh_token_and_stores_only_its_hash()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var login = await LoginAsync(client);

        Assert.False(string.IsNullOrWhiteSpace(login.RefreshToken));
        var accessToken = new JwtSecurityTokenHandler()
            .ReadJwtToken(login.Token);
        Assert.InRange(
            accessToken.ValidTo,
            DateTime.UtcNow.AddMinutes(14),
            DateTime.UtcNow.AddMinutes(16));

        await using var context = _fixture.CreateDbContext();
        var storedToken = await context.RefreshTokens.SingleAsync();

        Assert.NotEqual(login.RefreshToken, storedToken.TokenHash);
        Assert.Equal(64, storedToken.TokenHash.Length);
        Assert.InRange(
            storedToken.ExpiresAtUtc,
            DateTime.UtcNow.AddDays(6),
            DateTime.UtcNow.AddDays(7).AddSeconds(5));
    }

    [Fact]
    public async Task Refresh_rotates_token_and_returns_new_access_token()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var login = await LoginAsync(client);
        var refresh = await RefreshAsync(client, login.RefreshToken);

        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        var result = await refresh.Content
            .ReadFromJsonAsync<RefreshTokenResponse>();
        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.NotEqual(login.RefreshToken, result.RefreshToken);
        var originalAccessToken = new JwtSecurityTokenHandler().ReadJwtToken(login.Token);
        var refreshedAccessToken = new JwtSecurityTokenHandler().ReadJwtToken(result.AccessToken);
        var originalSessionId = originalAccessToken.Claims.Single(
            claim => claim.Type == "sessionId").Value;
        var refreshedSessionId = refreshedAccessToken.Claims.Single(
            claim => claim.Type == "sessionId").Value;
        Assert.True(long.TryParse(refreshedSessionId, out var sessionId) && sessionId > 0);
        Assert.Equal(originalSessionId, refreshedSessionId);

        await using var context = _fixture.CreateDbContext();
        var tokens = await context.RefreshTokens
            .OrderBy(token => token.CreatedAtUtc)
            .ToListAsync();

        Assert.Equal(2, tokens.Count);
        Assert.NotNull(tokens[0].RevokedAtUtc);
        Assert.Equal(
            tokens[1].RefreshTokenId,
            tokens[0].ReplacedByRefreshTokenId);
        Assert.Null(tokens[1].RevokedAtUtc);
    }

    [Fact]
    public async Task Old_refresh_token_is_rejected_after_rotation()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var login = await LoginAsync(client);
        var firstRefresh = await RefreshAsync(client, login.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, firstRefresh.StatusCode);

        var rejected = await RefreshAsync(client, login.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
    }

    [Fact]
    public async Task Reusing_revoked_token_revokes_the_entire_family()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var login = await LoginAsync(client);
        var firstRefresh = await RefreshAsync(client, login.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, firstRefresh.StatusCode);
        var rotated = await firstRefresh.Content
            .ReadFromJsonAsync<RefreshTokenResponse>();
        Assert.NotNull(rotated);

        var replay = await RefreshAsync(client, login.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        var descendant = await RefreshAsync(
            client,
            rotated.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, descendant.StatusCode);

        await using var context = _fixture.CreateDbContext();
        var family = await context.RefreshTokens.ToListAsync();
        Assert.Equal(2, family.Count);
        Assert.All(family, token => Assert.NotNull(token.RevokedAtUtc));
    }

    [Fact]
    public async Task Logout_revokes_the_current_refresh_session()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var login = await LoginAsync(client);
        var logout = await client.PostAsJsonAsync(
            "/api/Auth/logout",
            new RefreshTokenRequest
            {
                RefreshToken = login.RefreshToken
            });

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        var refresh = await RefreshAsync(client, login.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Logout_all_revokes_all_refresh_sessions_for_current_user()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var firstLogin = await LoginAsync(client);
        var secondLogin = await LoginAsync(client);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", firstLogin.Token);
        var logoutAll = await client.PostAsync(
            "/api/Auth/logout-all",
            content: null);

        Assert.Equal(HttpStatusCode.NoContent, logoutAll.StatusCode);

        client.DefaultRequestHeaders.Authorization = null;
        var firstRefresh = await RefreshAsync(
            client,
            firstLogin.RefreshToken);
        var secondRefresh = await RefreshAsync(
            client,
            secondLogin.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, firstRefresh.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, secondRefresh.StatusCode);
    }

    [Fact]
    public async Task Refresh_uses_current_database_role()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var login = await LoginAsync(client);
        var user = _fixture.Data.Users["accountant-a"];

        await using (var context = _fixture.CreateDbContext())
        {
            var storedUser = await context.Users.SingleAsync(
                item => item.UserId == user.UserId);
            storedUser.RoleId = _fixture.Data.Users["warden-a"].RoleId;
            await context.SaveChangesAsync();
        }

        var refresh = await RefreshAsync(client, login.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);

        var result = await refresh.Content
            .ReadFromJsonAsync<RefreshTokenResponse>();
        Assert.NotNull(result);
        var accessToken = new JwtSecurityTokenHandler()
            .ReadJwtToken(result.AccessToken);
        Assert.Contains(
            accessToken.Claims,
            claim =>
                (claim.Type == "role" ||
                 claim.Type == ClaimTypes.Role) &&
                claim.Value == "WARDEN");
    }

    [Fact]
    public async Task Refresh_rejects_inactive_users_and_revokes_their_family()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var login = await LoginAsync(client);
        var user = _fixture.Data.Users["accountant-a"];

        await using (var context = _fixture.CreateDbContext())
        {
            var storedUser = await context.Users.SingleAsync(
                item => item.UserId == user.UserId);
            storedUser.IsActive = false;
            await context.SaveChangesAsync();
        }

        var refresh = await RefreshAsync(client, login.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);

        await using var verificationContext = _fixture.CreateDbContext();
        var storedToken = await verificationContext.RefreshTokens.SingleAsync();
        Assert.NotNull(storedToken.RevokedAtUtc);
    }

    [Fact]
    public async Task Refresh_rejects_sessions_past_the_absolute_family_lifetime()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var login = await LoginAsync(client);

        await using (var context = _fixture.CreateDbContext())
        {
            var storedToken = await context.RefreshTokens.SingleAsync();
            storedToken.CreatedAtUtc = DateTime.UtcNow.AddDays(-31);
            storedToken.ExpiresAtUtc = DateTime.UtcNow.AddDays(1);
            await context.SaveChangesAsync();
        }

        var refresh = await RefreshAsync(client, login.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);

        await using var verificationContext = _fixture.CreateDbContext();
        var revokedToken =
            await verificationContext.RefreshTokens.SingleAsync();
        Assert.NotNull(revokedToken.RevokedAtUtc);
    }

    [Fact]
    public async Task Login_with_a_stale_role_is_rejected_without_creating_a_session()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        var gate = new UserLockGate();
        using var configuredFactory = CreateInterceptedFactory(factory, gate);
        using var actor = configuredFactory.CreateClient();
        var actorLogin = await LoginAsync(actor, "superadmin-a");
        actor.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", actorLogin.Token);
        using var client = configuredFactory.CreateClient();
        var target = _fixture.Data.Users["accountant-a"];

        gate.Arm();
        var loginTask = client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest { Username = "accountant-a", Password = TestDataSeeder.Password });
        try
        {
            await gate.WaitUntilBlockedAsync();
            var change = await actor.PutAsJsonAsync(
                "/api/User/assign-role",
                new AssignRoleDto
                {
                    UserId = target.UserId,
                    RoleId = _fixture.Data.Users["warden-a"].RoleId
                });
            Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        }
        finally
        {
            gate.Release();
        }

        var response = await loginTask.WaitAsync(TimeSpan.FromSeconds(15));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await using (var context = _fixture.CreateDbContext())
        {
            Assert.False(await context.RefreshTokens.AnyAsync(token => token.UserId == target.UserId));
            Assert.False(await context.UserSessions.AnyAsync(session => session.UserId == target.UserId));
        }

        var freshLogin = await LoginAsync(client);
        Assert.Equal(_fixture.Data.Users["warden-a"].RoleId, freshLogin.RoleId);
    }

    [Fact]
    public async Task Refresh_blocked_before_rotation_fails_after_role_change()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        var gate = new UserLockGate();
        using var configuredFactory = CreateInterceptedFactory(factory, gate);
        using var actor = configuredFactory.CreateClient();
        var actorLogin = await LoginAsync(actor, "superadmin-a");
        actor.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", actorLogin.Token);
        using var client = configuredFactory.CreateClient();
        var login = await LoginAsync(client);
        var target = _fixture.Data.Users["accountant-a"];

        gate.Arm();
        var refreshTask = RefreshAsync(client, login.RefreshToken);
        try
        {
            await gate.WaitUntilBlockedAsync();
            var change = await actor.PutAsJsonAsync(
                "/api/User/assign-role",
                new AssignRoleDto
                {
                    UserId = target.UserId,
                    RoleId = _fixture.Data.Users["warden-a"].RoleId
                });
            Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        }
        finally
        {
            gate.Release();
        }

        var response = await refreshTask.WaitAsync(TimeSpan.FromSeconds(15));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var oldAccessClient = configuredFactory.CreateClient();
        oldAccessClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.Token);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await oldAccessClient.GetAsync("/api/security/profile")).StatusCode);
        await using var context = _fixture.CreateDbContext();
        var token = await context.RefreshTokens.SingleAsync(item => item.UserId == target.UserId);
        var session = await context.UserSessions.SingleAsync(item => item.UserId == target.UserId);
        Assert.NotNull(token.RevokedAtUtc);
        Assert.NotNull(session.RevokedAtUtc);
    }

    [Fact]
    public async Task Refresh_committed_before_role_change_returns_revoked_tokens()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        var gate = new CommittedTransactionGate();
        using var configuredFactory = CreateInterceptedFactory(factory, gate);
        using var actor = configuredFactory.CreateClient();
        var actorLogin = await LoginAsync(actor, "superadmin-a");
        actor.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", actorLogin.Token);
        using var client = configuredFactory.CreateClient();
        var login = await LoginAsync(client);
        var target = _fixture.Data.Users["accountant-a"];

        gate.Arm();
        var refreshTask = RefreshAsync(client, login.RefreshToken);
        try
        {
            await gate.WaitUntilBlockedAsync();
            var change = await actor.PutAsJsonAsync(
                "/api/User/assign-role",
                new AssignRoleDto
                {
                    UserId = target.UserId,
                    RoleId = _fixture.Data.Users["warden-a"].RoleId
                });
            Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        }
        finally
        {
            gate.Release();
        }

        var response = await refreshTask.WaitAsync(TimeSpan.FromSeconds(15));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var refreshed = await response.Content.ReadFromJsonAsync<RefreshTokenResponse>();
        Assert.NotNull(refreshed);
        using var accessClient = configuredFactory.CreateClient();
        accessClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await accessClient.GetAsync("/api/security/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await RefreshAsync(client, refreshed.RefreshToken)).StatusCode);
        await using var context = _fixture.CreateDbContext();
        var tokens = await context.RefreshTokens
            .Where(item => item.UserId == target.UserId)
            .ToListAsync();
        Assert.Equal(2, tokens.Count);
        Assert.All(tokens, token => Assert.NotNull(token.RevokedAtUtc));
        Assert.NotNull((await context.UserSessions.SingleAsync(
            item => item.UserId == target.UserId)).RevokedAtUtc);
    }

    private WebApplicationFactory<Program> CreateInterceptedFactory(
        ApiFactory factory,
        IInterceptor interceptor)
    {
        return factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<HostelDbContext>();
                services.RemoveAll<DbContextOptions<HostelDbContext>>();
                services.AddDbContext<HostelDbContext>(options => options
                    .UseNpgsql(_fixture.ConnectionString)
                    .AddInterceptors(interceptor));
            }));
    }

    private sealed class UserLockGate : DbCommandInterceptor
    {
        private readonly TaskCompletionSource _blocked =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _armed;

        public void Arm() => Interlocked.Exchange(ref _armed, 1);
        public Task WaitUntilBlockedAsync() => _blocked.Task.WaitAsync(TimeSpan.FromSeconds(15));
        public void Release() => _release.TrySetResult();

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("SELECT * FROM users", StringComparison.OrdinalIgnoreCase) &&
                command.CommandText.Contains("\"TenantId\"", StringComparison.Ordinal) &&
                command.CommandText.Contains("FOR UPDATE", StringComparison.OrdinalIgnoreCase) &&
                Interlocked.CompareExchange(ref _armed, 0, 1) == 1)
            {
                _blocked.TrySetResult();
                await _release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            }

            return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private sealed class CommittedTransactionGate : DbTransactionInterceptor
    {
        private readonly TaskCompletionSource _blocked =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _armed;

        public void Arm() => Interlocked.Exchange(ref _armed, 1);
        public Task WaitUntilBlockedAsync() => _blocked.Task.WaitAsync(TimeSpan.FromSeconds(15));
        public void Release() => _release.TrySetResult();

        public override async Task TransactionCommittedAsync(
            DbTransaction transaction,
            TransactionEndEventData eventData,
            CancellationToken cancellationToken = default)
        {
            if (Interlocked.CompareExchange(ref _armed, 0, 1) == 1)
            {
                _blocked.TrySetResult();
                await _release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            }

            await base.TransactionCommittedAsync(transaction, eventData, cancellationToken);
        }
    }

    private static async Task<LoginResponse> LoginAsync(
        HttpClient client,
        string username = "accountant-a")
    {
        var response = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest
            {
                Username = username,
                Password = TestDataSeeder.Password
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        return login;
    }

    private static Task<HttpResponseMessage> RefreshAsync(
        HttpClient client,
        string refreshToken)
    {
        return client.PostAsJsonAsync(
            "/api/Auth/refresh",
            new RefreshTokenRequest
            {
                RefreshToken = refreshToken
            });
    }
}
