using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>One Primary ADMIN per tenant, chosen only by SUPER_ADMIN.</summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class PrimaryAdminIntegrationTests(PostgresFixture fixture)
{
    private const string Conflict = "changed since it was read";

    [Fact]
    public async Task Super_admin_designates_for_another_tenant_and_it_is_audited_there()
    {
        await using var app = await StartAsync();
        var admin = await AddUserAsync(TenantB, "ADMIN");
        using var client = await app.ClientAsync(admin);
        var grants = await GrantsAsync();
        Assert.Null(await ReadAsync(app.Platform, TenantB));

        await PutAsync(app.Platform, TenantB, admin.UserId, null, HttpStatusCode.OK);

        Assert.Equal(admin.UserId, await ReadAsync(app.Platform, TenantB));
        var audit = Assert.Single(await AuditsAsync());
        Assert.Equal("DesignatePrimaryAdmin", audit.ActionName);
        Assert.Equal(TenantB, audit.TenantId);
        Assert.Equal(fixture.Data.Users["superadmin-a"].UserId, audit.UserId);
        Assert.Contains("because", audit.Description);
        // The pointer grants nothing and does not disturb the new admin's sessions.
        Assert.Equal(grants, await GrantsAsync());
        Assert.Equal(admin.RoleId, (await UserAsync(admin.UserId)).RoleId);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/rbac/me/permissions")).StatusCode);
    }

    [Fact]
    public async Task Replacement_revokes_only_the_previous_admins_sessions()
    {
        await using var app = await StartAsync();
        var first = fixture.Data.Users["admin-a"];
        var second = await AddUserAsync(TenantA, "ADMIN");
        using var firstClient = await app.ClientAsync(first);
        using var secondClient = await app.ClientAsync(second);
        await PutAsync(app.Platform, TenantA, first.UserId, null, HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.OK, (await firstClient.GetAsync("/api/rbac/me/permissions")).StatusCode);

        await PutAsync(app.Platform, TenantA, second.UserId, first.UserId, HttpStatusCode.OK);

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await firstClient.GetAsync("/api/rbac/me/permissions")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await secondClient.GetAsync("/api/rbac/me/permissions")).StatusCode);
        await using var context = fixture.CreateDbContext();
        Assert.False(await context.RefreshTokens.IgnoreQueryFilters()
            .AnyAsync(item => item.UserId == first.UserId && item.RevokedAtUtc == null));
        var replaced = (await AuditsAsync())[^1];
        Assert.Equal("ReplacePrimaryAdmin", replaced.ActionName);
        Assert.Contains($"\"Before\":{first.UserId}", replaced.Description);
        var previous = await UserAsync(first.UserId);
        Assert.True(previous.IsActive);
        Assert.Equal(first.RoleId, previous.RoleId);
    }

    [Theory]
    [InlineData("warden-a")]
    [InlineData("accountant-a")]
    [InlineData("superadmin-a")]
    public async Task A_user_who_is_not_an_admin_is_rejected(string username)
    {
        await using var app = await StartAsync();

        await PutAsync(app.Platform, TenantA, fixture.Data.Users[username].UserId, null, HttpStatusCode.Conflict);

        await AssertNothingDesignatedAsync();
    }

    [Fact]
    public async Task Other_invalid_targets_and_requests_are_rejected()
    {
        await using var app = await StartAsync();
        var admin = fixture.Data.Users["admin-a"];
        var foreign = await AddUserAsync(TenantB, "ADMIN");
        var inactive = await AddUserAsync(TenantA, "ADMIN", active: false);

        await PutAsync(app.Platform, TenantA, foreign.UserId, null, HttpStatusCode.NotFound);
        await PutAsync(app.Platform, TenantA, 999999, null, HttpStatusCode.NotFound);
        await PutAsync(app.Platform, 999999, admin.UserId, null, HttpStatusCode.NotFound);
        await PutAsync(app.Platform, TenantA, inactive.UserId, null, HttpStatusCode.Conflict);
        await PutAsync(app.Platform, TenantA, 0, null, HttpStatusCode.BadRequest);
        foreach (var reason in new[] { null, "  ", new string('x', 501) })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await app.Platform.PutAsJsonAsync(
                Url(TenantA), new { admin.UserId, Reason = reason })).StatusCode);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await app.Platform.GetAsync(Url(999999))).StatusCode);

        await AssertNothingDesignatedAsync();
    }

    [Theory]
    [InlineData("admin-a")]
    [InlineData("warden-a")]
    [InlineData("accountant-a")]
    [InlineData("student-a")]
    public async Task Only_super_admin_may_read_or_change_it(string username)
    {
        await using var app = await StartAsync();
        using var client = await app.ClientAsync(fixture.Data.Users[username]);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url(TenantA))).StatusCode);
        await PutAsync(client, TenantA, fixture.Data.Users["admin-a"].UserId, null, HttpStatusCode.Forbidden);
        using var anonymous = app.Factory.CreateClient();
        await PutAsync(anonymous, TenantA, fixture.Data.Users["admin-a"].UserId, null, HttpStatusCode.Unauthorized);

        await AssertNothingDesignatedAsync();
    }

    [Fact]
    public async Task A_stale_caller_cannot_overwrite_and_repeating_changes_nothing()
    {
        await using var app = await StartAsync();
        var first = fixture.Data.Users["admin-a"];
        var second = await AddUserAsync(TenantA, "ADMIN");
        using var firstClient = await app.ClientAsync(first);
        await PutAsync(app.Platform, TenantA, first.UserId, null, HttpStatusCode.OK);

        var body = await PutAsync(app.Platform, TenantA, second.UserId, null, HttpStatusCode.Conflict);
        Assert.Contains(Conflict, body);
        await PutAsync(app.Platform, TenantA, first.UserId, first.UserId, HttpStatusCode.OK);

        Assert.Equal(first.UserId, await ReadAsync(app.Platform, TenantA));
        Assert.Single(await AuditsAsync());
        Assert.Equal(HttpStatusCode.OK, (await firstClient.GetAsync("/api/rbac/me/permissions")).StatusCode);
    }

    [Fact]
    public async Task Simultaneous_designations_apply_exactly_once()
    {
        await using var app = await StartAsync();
        var candidates = new[] { fixture.Data.Users["admin-a"], await AddUserAsync(TenantA, "ADMIN") };

        var statuses = await Task.WhenAll(Enumerable.Range(0, 8).Select(async number =>
        {
            using var response = await app.Platform.PutAsJsonAsync(Url(TenantA), new
            {
                candidates[number % 2].UserId, ExpectedPrimaryAdminUserId = (long?)null, Reason = "race"
            });
            return (response.StatusCode, Candidate: candidates[number % 2].UserId);
        }));

        var winner = await ReadAsync(app.Platform, TenantA);
        Assert.Single(await AuditsAsync());
        // Requests for the winner that arrived later still conflict: they expected no designation.
        Assert.Single(statuses, item => item.StatusCode == HttpStatusCode.OK);
        Assert.Equal(winner, statuses.Single(item => item.StatusCode == HttpStatusCode.OK).Candidate);
        Assert.Equal(7, statuses.Count(item => item.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task The_designated_admin_cannot_be_demoted_or_deactivated_until_replaced()
    {
        await using var app = await StartAsync();
        var primary = fixture.Data.Users["admin-a"];
        var successor = await AddUserAsync(TenantA, "ADMIN");
        await PutAsync(app.Platform, TenantA, primary.UserId, null, HttpStatusCode.OK);
        var warden = fixture.Data.Users["warden-a"].RoleId;

        var demote = await app.Platform.PutAsJsonAsync("/api/User/assign-role",
            new { primary.UserId, RoleId = warden });
        var deactivate = await app.Platform.PatchAsync($"/api/User/{primary.UserId}/deactivate", null);
        foreach (var response in new[] { demote, deactivate })
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Contains("Primary ADMIN", await response.Content.ReadAsStringAsync());
        }
        // Another ADMIN cannot demote them either, not even to a tenant role.
        long custom;
        await using (var context = fixture.CreateDbContext())
        {
            var role = new SystemRole
            {
                TenantId = TenantA, RoleCode = "OFFICE", RoleName = "Office", CreatedAt = DateTime.UtcNow
            };
            context.SystemRoles.Add(role);
            await context.SaveChangesAsync();
            custom = role.RoleId;
        }
        using var peer = await app.ClientAsync(successor);
        Assert.Equal(HttpStatusCode.Conflict, (await peer.PutAsJsonAsync("/api/User/assign-role",
            new { primary.UserId, RoleId = custom })).StatusCode);
        var unchanged = await UserAsync(primary.UserId);
        Assert.True(unchanged.IsActive);
        Assert.Equal(primary.RoleId, unchanged.RoleId);

        await PutAsync(app.Platform, TenantA, successor.UserId, primary.UserId, HttpStatusCode.OK);

        Assert.Equal(HttpStatusCode.OK,
            (await app.Platform.PatchAsync($"/api/User/{primary.UserId}/deactivate", null)).StatusCode);
    }

    [Fact]
    public async Task An_audit_failure_rolls_back_the_change_and_the_revocation()
    {
        await using var app = await StartAsync();
        var first = fixture.Data.Users["admin-a"];
        var second = await AddUserAsync(TenantA, "ADMIN");
        using var firstClient = await app.ClientAsync(first);
        await PutAsync(app.Platform, TenantA, first.UserId, null, HttpStatusCode.OK);
        await using var failing = app.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IAuditLogService>();
            services.AddScoped<IAuditLogService, FailingAudit>();
        }));
        using var client = failing.CreateClient();
        client.DefaultRequestHeaders.Authorization = app.Platform.DefaultRequestHeaders.Authorization;

        await PutAsync(client, TenantA, second.UserId, first.UserId, HttpStatusCode.InternalServerError);

        Assert.True(await HasLiveSessionAsync(first.UserId));
        Assert.Single(await AuditsAsync());

        Assert.Equal(first.UserId, await ReadAsync(app.Platform, TenantA));
        Assert.Equal(HttpStatusCode.OK, (await firstClient.GetAsync("/api/rbac/me/permissions")).StatusCode);
    }

    [Theory]
    [InlineData("\"LockoutEndAtUtc\" = now() + interval '1 day'")]
    [InlineData("\"IsActive\" = FALSE")]
    public async Task A_locked_or_inactive_primary_admin_can_be_replaced_without_changing_them(string state)
    {
        await using var app = await StartAsync();
        var first = fixture.Data.Users["admin-a"];
        var second = await AddUserAsync(TenantA, "ADMIN");
        using var firstClient = await app.ClientAsync(first);
        await PutAsync(app.Platform, TenantA, first.UserId, null, HttpStatusCode.OK);
        await ExecuteAsync(fixture.ConnectionString, $"UPDATE users SET {state} WHERE \"UserId\" = {first.UserId}");
        var before = await UserAsync(first.UserId);
        var accounts = await AccountsAsync();
        var grants = await GrantsAsync();

        await PutAsync(app.Platform, TenantA, second.UserId, first.UserId, HttpStatusCode.OK);

        // Roles, grants, passwords and account state are all exactly as before.
        Assert.Equal(accounts, await AccountsAsync());
        Assert.Equal(grants, await GrantsAsync());
        var after = await UserAsync(first.UserId);
        Assert.Equal(before.LockoutEndAtUtc, after.LockoutEndAtUtc);
        Assert.False(await HasLiveSessionAsync(first.UserId));
    }

    [Fact]
    public async Task A_sole_admin_who_lost_access_has_no_platform_replacement_path()
    {
        await using var app = await StartAsync();
        var only = await AddUserAsync(TenantB, "ADMIN");
        await PutAsync(app.Platform, TenantB, only.UserId, null, HttpStatusCode.OK);
        await ExecuteAsync(fixture.ConnectionString,
            $"UPDATE users SET \"LockoutEndAtUtc\" = now() + interval '1 day' WHERE \"UserId\" = {only.UserId}");

        using var response = await app.Platform.PostAsJsonAsync("/api/User", new
        {
            TenantId = TenantB, Username = "second-admin", Password = TestDataSeeder.Password,
            FullName = "Second Admin", only.RoleId
        });

        // Current rule, pinned until a recovery policy is decided.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("first active ADMIN", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Replacement_and_removal_of_the_successor_cannot_both_happen(bool demote)
    {
        await using var app = await StartAsync();
        var primary = fixture.Data.Users["admin-a"];
        await PutAsync(app.Platform, TenantA, primary.UserId, null, HttpStatusCode.OK);
        var warden = fixture.Data.Users["warden-a"].RoleId;

        for (var round = 0; round < 6; round++)
        {
            var successor = await AddUserAsync(TenantA, "ADMIN");
            Task<HttpResponseMessage> Replace() => app.Platform.PutAsJsonAsync(Url(TenantA), new
            {
                successor.UserId, ExpectedPrimaryAdminUserId = primary.UserId, Reason = "race"
            });
            Task<HttpResponseMessage> Remove() => demote
                ? app.Platform.PutAsJsonAsync("/api/User/assign-role", new { successor.UserId, RoleId = warden })
                : app.Platform.PatchAsync($"/api/User/{successor.UserId}/deactivate", null);

            // Hold the tenant so that both requests are queued behind the same lock.
            await using var holder = await HoldAsync(
                $"SELECT 1 FROM tenants WHERE \"TenantId\" = {TenantA} FOR UPDATE");
            var first = round % 2 == 0 ? Replace() : Remove();
            await WaitForBlockedAsync(1);
            var second = round % 2 == 0 ? Remove() : Replace();
            await WaitForBlockedAsync(2);
            Assert.False(first.IsCompleted || second.IsCompleted);
            await holder.Transaction.CommitAsync();
            var responses = await Task.WhenAll(first, second);

            Assert.Single(responses, item => item.StatusCode == HttpStatusCode.OK);
            Assert.Single(responses, item => item.StatusCode == HttpStatusCode.Conflict);
            var designated = (await ReadAsync(app.Platform, TenantA))!.Value;
            var holderOfRole = await UserAsync(designated);
            Assert.True(holderOfRole.IsActive);
            Assert.Equal(primary.RoleId, holderOfRole.RoleId);
            if (designated != primary.UserId)
            {
                await PutAsync(app.Platform, TenantA, primary.UserId, designated, HttpStatusCode.OK);
            }
        }
    }

    [Fact]
    public async Task Replacing_while_the_previous_admin_signs_in_does_not_deadlock()
    {
        await using var app = await StartAsync();
        var first = fixture.Data.Users["admin-a"];
        var second = await AddUserAsync(TenantA, "ADMIN");
        await PutAsync(app.Platform, TenantA, first.UserId, null, HttpStatusCode.OK);

        // Sign-in and refresh lock the user, then reference the tenant when they insert a session.
        await using var signIn = await HoldAsync(
            $"SELECT 1 FROM users WHERE \"UserId\" = {first.UserId} FOR UPDATE");
        var replacement = app.Platform.PutAsJsonAsync(Url(TenantA), new
        {
            second.UserId, ExpectedPrimaryAdminUserId = first.UserId, Reason = "during sign-in"
        });
        await WaitForBlockedAsync(1);
        await using (var reference = new NpgsqlCommand(
            $"SELECT 1 FROM tenants WHERE \"TenantId\" = {TenantA} FOR KEY SHARE", signIn.Connection,
            signIn.Transaction))
        {
            await reference.ExecuteScalarAsync();
        }
        await signIn.Transaction.CommitAsync();

        Assert.Equal(HttpStatusCode.OK, (await replacement).StatusCode);
    }

    [Fact]
    public async Task Platform_sees_only_the_designation_history_of_the_requested_tenant()
    {
        await using var app = await StartAsync();
        var first = await AddUserAsync(TenantB, "ADMIN");
        var second = await AddUserAsync(TenantB, "ADMIN");
        await PutAsync(app.Platform, TenantA, fixture.Data.Users["admin-a"].UserId, null, HttpStatusCode.OK);
        await PutAsync(app.Platform, TenantB, first.UserId, null, HttpStatusCode.OK);
        await PutAsync(app.Platform, TenantB, second.UserId, first.UserId, HttpStatusCode.OK);
        await using (var context = fixture.CreateDbContext())
        {
            context.AuditLogs.Add(new AuditLog
            {
                TenantId = TenantB, UserId = first.UserId, ModuleName = "Tenant", ActionName = "Other",
                EntityName = "Tenant", EntityId = TenantB, Description = "tenant business data",
                CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        var body = await app.Platform.GetStringAsync(Url(TenantB) + "/history");

        using var json = JsonDocument.Parse(body);
        var entries = json.RootElement.EnumerateArray().ToList();
        Assert.Equal(2, entries.Count);
        Assert.Equal("ReplacePrimaryAdmin", entries[0].GetProperty("action").GetString());
        Assert.Equal(first.UserId, entries[0].GetProperty("previousUserId").GetInt64());
        Assert.Equal(second.UserId, entries[0].GetProperty("newUserId").GetInt64());
        Assert.Equal("because", entries[0].GetProperty("reason").GetString());
        Assert.Equal(fixture.Data.Users["superadmin-a"].UserId, entries[0].GetProperty("actorUserId").GetInt64());
        Assert.Equal(new[] { "action", "actorUserId", "createdAtUtc", "newUserId", "previousUserId", "reason" },
            entries[0].EnumerateObject().Select(item => item.Name).Order(StringComparer.Ordinal));
        Assert.DoesNotContain("business data", body);
        using var customer = await app.ClientAsync(first);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await customer.GetAsync(Url(TenantB) + "/history")).StatusCode);
    }

    [Fact]
    public async Task Migration_leaves_tenants_empty_and_the_database_stays_tenant_safe()
    {
        var databaseName = $"primary_admin_{Guid.NewGuid():N}";
        await ExecuteAsync(fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = databaseName, Pooling = false
        }.ConnectionString;
        try
        {
            await using var context = new HostelDbContext(
                new DbContextOptionsBuilder<HostelDbContext>().UseNpgsql(connectionString).Options);
            var migrator = context.GetService<IMigrator>();
            var previous = context.Database.GetMigrations()
                .TakeWhile(id => !id.EndsWith("_AddTenantPrimaryAdmin", StringComparison.Ordinal)).Last();
            await migrator.MigrateAsync(previous);
            const string tenant = """
                INSERT INTO tenants ("TenantCode", "OrganizationName", "BusinessMode", "FlatModeEnabled",
                    "IsActive", "CreatedAt", "UpdatedAt")
                """;
            await ExecuteAsync(connectionString, tenant + """
                 VALUES ('ONE', 'One', 'Hostel', FALSE, TRUE, now(), now()),
                        ('TWO', 'Two', 'Hostel', FALSE, TRUE, now(), now());
                INSERT INTO users ("TenantId", "Username", "FullName", "PasswordHash", "RoleId", "IsActive", "CreatedAt")
                SELECT t."TenantId", t."TenantCode", 'Admin', 'x', r."RoleId", TRUE, now()
                FROM tenants t CROSS JOIN system_roles r WHERE r."RoleCode" = 'ADMIN';
                """);

            await migrator.MigrateAsync();

            Assert.Equal(2L, await CountAsync(connectionString,
                "SELECT count(*) FROM tenants WHERE \"PrimaryAdminUserId\" IS NULL"));
            // New tenants still receive a generated id.
            await ExecuteAsync(connectionString, tenant +
                " VALUES ('NEW', 'New', 'Hostel', FALSE, TRUE, now(), now())");
            var foreign = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(connectionString, """
                UPDATE tenants SET "PrimaryAdminUserId" = (SELECT "UserId" FROM users WHERE "Username" = 'TWO')
                WHERE "TenantCode" = 'ONE'
                """));
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, foreign.SqlState);

            await ExecuteAsync(connectionString, """
                UPDATE tenants SET "PrimaryAdminUserId" = (SELECT "UserId" FROM users WHERE "Username" = 'ONE')
                WHERE "TenantCode" = 'ONE'
                """);
            var refused = await Assert.ThrowsAsync<PostgresException>(() => migrator.MigrateAsync(previous));
            Assert.Contains("designations exist", refused.MessageText);

            await ExecuteAsync(connectionString, "UPDATE tenants SET \"PrimaryAdminUserId\" = NULL");
            await migrator.MigrateAsync(previous);
            Assert.Equal(2L, await CountAsync(connectionString, "SELECT count(*) FROM users"));
            await migrator.MigrateAsync();
        }
        finally
        {
            await ExecuteAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    private long TenantA => fixture.Data.TenantA.TenantId;

    private long TenantB => fixture.Data.TenantB.TenantId;

    private static string Url(long tenantId) => $"/api/Tenant/{tenantId}/primary-admin";

    private static async Task<string> PutAsync(
        HttpClient client, long tenantId, long userId, long? expected, HttpStatusCode status)
    {
        using var response = await client.PutAsJsonAsync(Url(tenantId),
            new { UserId = userId, ExpectedPrimaryAdminUserId = expected, Reason = "because" });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == status, $"{(int)response.StatusCode} {body}");
        return body;
    }

    private static async Task<long?> ReadAsync(HttpClient client, long tenantId)
    {
        using var json = JsonDocument.Parse(await client.GetStringAsync(Url(tenantId)));
        var value = json.RootElement.GetProperty("primaryAdminUserId");
        return value.ValueKind == JsonValueKind.Null ? null : value.GetInt64();
    }

    private async Task<User> AddUserAsync(long tenantId, string roleCode, bool active = true)
    {
        await using var context = fixture.CreateDbContext();
        var role = await context.SystemRoles.SingleAsync(item => item.TenantId == null && item.RoleCode == roleCode);
        var user = new User
        {
            TenantId = tenantId, RoleId = role.RoleId, Username = $"added-{Guid.NewGuid():N}",
            FullName = "Added", PasswordHash = "unused", IsActive = active, CreatedAt = DateTime.UtcNow
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        user.Role = role;
        return user;
    }

    private async Task<User> UserAsync(long userId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Users.IgnoreQueryFilters().SingleAsync(item => item.UserId == userId);
    }

    private async Task<List<string>> AccountsAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.Users.IgnoreQueryFilters().OrderBy(item => item.UserId)
            .Select(item => item.UserId + "|" + item.RoleId + "|" + item.IsActive + "|" + item.PasswordHash)
            .ToListAsync();
    }

    private async Task<bool> HasLiveSessionAsync(long userId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.RefreshTokens.IgnoreQueryFilters()
                .AnyAsync(item => item.UserId == userId && item.RevokedAtUtc == null) ||
            await context.UserSessions.IgnoreQueryFilters()
                .AnyAsync(item => item.UserId == userId && item.RevokedAtUtc == null);
    }

    private async Task<Held> HoldAsync(string sql)
    {
        var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        var transaction = await connection.BeginTransactionAsync();
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        await command.ExecuteScalarAsync();
        return new Held(connection, transaction);
    }

    private async Task WaitForBlockedAsync(long expected)
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            if (await CountAsync(fixture.ConnectionString,
                    "SELECT count(*) FROM pg_stat_activity " +
                    "WHERE datname = current_database() AND wait_event_type = 'Lock'") >= expected)
            {
                return;
            }
            await Task.Delay(25);
        }
        Assert.Fail($"Expected {expected} requests to be waiting for a lock.");
    }

    private sealed record Held(NpgsqlConnection Connection, NpgsqlTransaction Transaction) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await Transaction.DisposeAsync();
            await Connection.DisposeAsync();
        }
    }

    private async Task<List<AuditLog>> AuditsAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.AuditLogs.IgnoreQueryFilters().Where(item => item.ModuleName == "Tenant")
            .OrderBy(item => item.AuditLogId).ToListAsync();
    }

    private async Task<List<string>> GrantsAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.RolePermissionGrants.OrderBy(item => item.Id)
            .Select(item => item.RoleId + "|" + item.PermissionCode).ToListAsync();
    }

    private async Task AssertNothingDesignatedAsync()
    {
        await using var context = fixture.CreateDbContext();
        Assert.False(await context.Tenants.AnyAsync(item => item.PrimaryAdminUserId != null));
        Assert.Empty(await AuditsAsync());
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<long> CountAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private async Task<App> StartAsync()
    {
        await fixture.ResetAndSeedAsync();
        var app = new App(new ApiFactory(fixture.ConnectionString));
        app.Platform = await app.ClientAsync(fixture.Data.Users["superadmin-a"]);
        return app;
    }

    private sealed class App(ApiFactory factory) : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory => factory;
        public HttpClient Platform { get; set; } = null!;

        public async Task<HttpClient> ClientAsync(User user)
        {
            var token = await TestJwtTokenFactory.CreateAccessTokenAsync(factory.Services, user);
            var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new("Bearer", token);
            return client;
        }

        public async ValueTask DisposeAsync()
        {
            Platform.Dispose();
            await factory.DisposeAsync();
        }
    }

    private sealed class FailingAudit : IAuditLogService
    {
        public Task LogAsync(string moduleName, string actionName, string entityName, long entityId,
            string description) => throw new InvalidOperationException("audit unavailable");

        public Task LogForUserAsync(long userId, long tenantId, string moduleName, string actionName,
            string entityName, long entityId, string description) =>
            throw new InvalidOperationException("audit unavailable");

        public Task<List<AuditLog>> GetRecentAsync() => Task.FromResult(new List<AuditLog>());
    }
}
