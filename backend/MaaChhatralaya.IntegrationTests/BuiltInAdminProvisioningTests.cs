using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>The migration creates the built-in ADMIN role only when it is missing.</summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class BuiltInAdminProvisioningTests(PostgresFixture fixture)
{
    private const string Migration = "20261217190709_ProvisionBuiltInAdminRole";

    private static readonly string[] AdminPermissions =
    [
        "attendance.mark", "attendance.view", "finance.balance-transfer", "finance.reporting.read", "rbac.roles.manage", "staff.view",
        "structure.floor.create", "structure.floor.deactivate", "structure.floor.reactivate",
        "structure.floor.update", "structure.room.assign-floor", "structure.view",
        "structure.wing.create", "structure.wing.deactivate", "structure.wing.reactivate",
        "structure.wing.update", "student.view"
    ];

    private const string AdminGrants = """
        SELECT g."PermissionCode" FROM "RolePermissionGrants" g
        JOIN system_roles r ON r."RoleId" = g."RoleId"
        WHERE r."TenantId" IS NULL AND r."RoleCode" = 'ADMIN' AND r."IsSystemRole" AND g."TenantId" IS NULL
        ORDER BY 1
        """;

    private const string AllRoles =
        """SELECT concat_ws('|', "RoleId", "TenantId", "RoleCode", "RoleName", "IsSystemRole") FROM system_roles ORDER BY 1""";

    // The later AddStaffViewPermission, AddAttendanceMarkPermission and AddAttendanceViewPermission migrations
    // legitimately add staff.view, attendance.mark, attendance.view and student.view; every other grant must be left exactly as it was.
    private const string AllGrantsExceptStaffView =
        """SELECT concat_ws('|', "RoleId", "TenantId", "PermissionCode") FROM "RolePermissionGrants" WHERE "PermissionCode" NOT IN ('staff.view', 'attendance.mark', 'attendance.view', 'student.view') ORDER BY 1""";

    private const string StaffViewGrants = """
        SELECT r."RoleCode" FROM "RolePermissionGrants" g JOIN system_roles r ON r."RoleId" = g."RoleId"
        WHERE g."PermissionCode" = 'staff.view' ORDER BY 1
        """;

    private const string AllGrants =
        """SELECT concat_ws('|', "RoleId", "TenantId", "PermissionCode") FROM "RolePermissionGrants" ORDER BY 1""";

    [Fact]
    public async Task An_empty_database_gets_one_admin_role_with_the_built_in_grants_only()
    {
        await using var database = await TemporaryDatabase.CreateAsync(fixture);

        await database.MigrateAsync();

        Assert.Equal(["ADMIN"], await database.QueryAsync("""SELECT "RoleCode" FROM system_roles"""));
        Assert.Equal(AdminPermissions, (await database.QueryAsync(AdminGrants)).Order(StringComparer.Ordinal));
        Assert.Equal(["17"], await database.QueryAsync("""SELECT count(*)::text FROM "RolePermissionGrants" """));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_existing_admin_and_all_other_data_are_left_unchanged(bool withGrant)
    {
        await using var database = await TemporaryDatabase.CreateAsync(fixture);
        await database.MigrateToPreviousAsync();
        await database.ExecuteAsync("""
            INSERT INTO system_roles ("TenantId", "RoleCode", "RoleName", "Permissions", "IsSystemRole", "CreatedAt")
            VALUES (NULL, 'ADMIN', 'Existing admin', '{}', TRUE, now()),
                   (NULL, 'SUPER_ADMIN', 'Super Admin', '{}', TRUE, now()),
                   (NULL, 'WARDEN', 'Warden', '{}', TRUE, now());
            INSERT INTO "RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
            SELECT "RoleId", NULL, 'structure.view' FROM system_roles WHERE "RoleCode" = 'SUPER_ADMIN';
            """);
        if (withGrant)
        {
            await database.ExecuteAsync("""
                INSERT INTO "RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
                SELECT "RoleId", NULL, 'finance.reporting.read' FROM system_roles WHERE "RoleCode" = 'ADMIN';
                """);
        }
        var roles = await database.QueryAsync(AllRoles);
        var grants = await database.QueryAsync(AllGrantsExceptStaffView);

        await database.MigrateAsync();

        Assert.Equal(roles, await database.QueryAsync(AllRoles));
        Assert.Equal(grants, await database.QueryAsync(AllGrantsExceptStaffView));
        // Only the two built-in owner roles gain it; the existing WARDEN does not.
        Assert.Equal(["ADMIN", "SUPER_ADMIN"], await database.QueryAsync(StaffViewGrants));
    }

    [Fact]
    public async Task Rolling_back_keeps_the_role_and_reapplying_does_not_duplicate_it()
    {
        await using var database = await TemporaryDatabase.CreateAsync(fixture);
        await database.MigrateAsync();
        var roles = await database.QueryAsync(AllRoles);
        var grants = await database.QueryAsync(AllGrants);

        await database.MigrateToPreviousAsync();
        Assert.Equal(roles, await database.QueryAsync(AllRoles));
        await database.MigrateAsync();

        Assert.Equal(roles, await database.QueryAsync(AllRoles));
        Assert.Equal(grants, await database.QueryAsync(AllGrants));
    }

    [Theory]
    [InlineData("ADMIN")]
    [InlineData("admin")]
    public async Task A_look_alike_global_role_stops_the_migration_without_changes(string roleCode)
    {
        await using var database = await TemporaryDatabase.CreateAsync(fixture);
        await database.MigrateToPreviousAsync();
        await database.ExecuteAsync($"""
            INSERT INTO system_roles ("TenantId", "RoleCode", "RoleName", "Permissions", "IsSystemRole", "CreatedAt")
            VALUES (NULL, '{roleCode}', 'Custom', 'x', FALSE, now());
            """);
        var roles = await database.QueryAsync(AllRoles);

        var refused = await Assert.ThrowsAsync<PostgresException>(() => database.MigrateAsync());

        Assert.Contains("not the built-in role", refused.MessageText);
        Assert.Equal(roles, await database.QueryAsync(AllRoles));
        Assert.Empty(await database.QueryAsync(AllGrants));
        Assert.Empty(await database.QueryAsync(
            $"""SELECT "MigrationId" FROM "__EFMigrationsHistory" WHERE "MigrationId" = '{Migration}'"""));
    }

    [Fact]
    public async Task The_provisioned_admin_manages_its_tenant_but_not_the_platform()
    {
        await using var database = await TemporaryDatabase.CreateAsync(fixture);
        await database.MigrateAsync();
        User admin;
        User outsider;
        await using (var context = database.CreateContext())
        {
            var role = await context.SystemRoles.SingleAsync(item => item.RoleCode == "ADMIN");
            var tenants = new[] { "ONE", "TWO" }.Select(code => new Tenant
            {
                TenantCode = code, OrganizationName = code, BusinessMode = "Hostel",
                IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            }).ToList();
            context.Tenants.AddRange(tenants);
            await context.SaveChangesAsync();
            var users = tenants.Select(tenant => new User
            {
                TenantId = tenant.TenantId, RoleId = role.RoleId, Username = $"admin-{tenant.TenantCode}",
                FullName = "Admin", PasswordHash = "unused", IsActive = true, CreatedAt = DateTime.UtcNow
            }).ToList();
            context.Users.AddRange(users);
            await context.SaveChangesAsync();
            (admin, outsider) = (users[0], users[1]);
            admin.Role = role;
        }
        await using var factory = new ApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new("Bearer", await TestJwtTokenFactory.CreateAccessTokenAsync(factory.Services, admin));

        using var mine = JsonDocument.Parse(await client.GetStringAsync("/api/rbac/me/permissions"));
        // Permissions that the application ties to the role itself are not grant rows.
        Assert.Equal(AdminPermissions, mine.RootElement.EnumerateArray()
            .Select(item => item.GetProperty("code").GetString()!)
            .Where(code => !code.StartsWith("attendance.correct", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/rbac/roles")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/rbac/users/{outsider.UserId}/permissions")).StatusCode);

        foreach (var url in new[]
        {
            "/api/Tenant", $"/api/subscriptions/tenants/{outsider.TenantId}", "/api/subscriptions/plans",
            "/api/AuditLog/recent"
        })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(
            $"/api/subscriptions/tenants/{outsider.TenantId}/suspend", new { Reason = "no" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(
            "/api/rbac/permissions", new { Code = "platform.x", Description = "x" })).StatusCode);
    }

    private sealed class TemporaryDatabase(PostgresFixture fixture, string name, string connectionString)
        : IAsyncDisposable
    {
        public string ConnectionString => connectionString;

        public static async Task<TemporaryDatabase> CreateAsync(PostgresFixture fixture)
        {
            var name = $"admin_provisioning_{Guid.NewGuid():N}";
            await RunAsync(fixture.ConnectionString, $"CREATE DATABASE {name}");
            var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
            {
                Database = name, Pooling = false
            }.ConnectionString;
            return new TemporaryDatabase(fixture, name, connectionString);
        }

        public HostelDbContext CreateContext() =>
            new(new DbContextOptionsBuilder<HostelDbContext>().UseNpgsql(connectionString).Options);

        public async Task MigrateAsync(string? target = null)
        {
            await using var context = CreateContext();
            await context.GetService<IMigrator>().MigrateAsync(target);
        }

        /// <summary>Stops just before the provisioning migration, whatever else precedes it.</summary>
        public async Task MigrateToPreviousAsync()
        {
            await using var context = CreateContext();
            var previous = context.Database.GetMigrations().TakeWhile(id => id != Migration).Last();
            await context.GetService<IMigrator>().MigrateAsync(previous);
        }

        public Task ExecuteAsync(string sql) => RunAsync(connectionString, sql);

        public async Task<List<string>> QueryAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();
            var rows = new List<string>();
            while (await reader.ReadAsync())
            {
                rows.Add(reader.GetString(0));
            }
            return rows;
        }

        public async ValueTask DisposeAsync() =>
            await RunAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {name} WITH (FORCE)");

        private static async Task RunAsync(string target, string sql)
        {
            await using var connection = new NpgsqlConnection(target);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        }
    }
}
