using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.Rbac;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Bulk attendance marking is authorized by the attendance.mark permission, not role names. The built-in
/// ADMIN, SUPER_ADMIN and WARDEN roles keep access through default grants; nobody else gains any.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class BulkAttendancePermissionTests(PostgresFixture fixture)
{
    private const string Code = "attendance.mark";
    private const string Url = "/api/Attendance/mark/bulk";

    [Fact]
    public void The_permission_is_named_and_reserved_for_the_built_in_roles()
    {
        Assert.Equal(Code, PermissionCodes.MarkAttendance);
        // WARDEN must hold it, so it is not owner-only; it is reserved for the three built-in roles instead.
        Assert.Equal([Code, PermissionCodes.ViewAttendance], PermissionCodes.BuiltInRoleOnlyPermissions);
        Assert.Equal(["ADMIN", "SUPER_ADMIN", "WARDEN"], PermissionCodes.BuiltInRoleOnlyRoleCodes);
        Assert.DoesNotContain(Code, PermissionCodes.OwnerOnlyPermissions);
        Assert.DoesNotContain(Code, PermissionCodes.BuiltInOwnerPermissions);
    }

    [Fact]
    public async Task The_migration_defines_it_and_grants_it_to_exactly_the_three_roles_that_mark_today()
    {
        await fixture.ResetAndSeedAsync();
        await using var context = fixture.CreateDbContext();

        Assert.True(await context.PermissionDefinitions.AnyAsync(item => item.Code == Code));
        var holders = await (from grant in context.RolePermissionGrants.IgnoreQueryFilters()
                             join role in context.SystemRoles.IgnoreQueryFilters() on grant.RoleId equals role.RoleId
                             where grant.PermissionCode == Code
                             select new { role.RoleCode, grant.TenantId, role.IsSystemRole, RoleTenant = role.TenantId })
            .ToListAsync();
        Assert.Equal(["ADMIN", "SUPER_ADMIN", "WARDEN"], holders.Select(item => item.RoleCode).Order().ToList());
        Assert.All(holders, item =>
        {
            Assert.Null(item.TenantId);
            Assert.Null(item.RoleTenant);
            Assert.True(item.IsSystemRole);
        });
    }

    [Fact]
    public async Task The_route_uses_the_permission_policy_and_no_role_names()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        var provider = factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();
        Assert.NotNull(await provider.GetPolicyAsync(Code));

        var routes = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(item => string.Equals(item.RoutePattern.RawText?.TrimStart('/'), "api/Attendance/mark/bulk",
                StringComparison.OrdinalIgnoreCase))
            .ToList();

        var endpoint = Assert.Single(routes);
        var authorize = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
        Assert.Contains(authorize, item => item.Policy == Code);
        Assert.All(authorize, item => Assert.True(string.IsNullOrEmpty(item.Roles)));
    }

    [Theory]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Access_matches_the_previous_role_gate(string username, HttpStatusCode expected)
    {
        var (factory, _) = await StartAsync();
        using var _f = factory;
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);

        using var response = await client.PostAsJsonAsync(Url, Batch());

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(expected == HttpStatusCode.OK ? 1 : 0, await RecordsAsync());
    }

    [Fact]
    public async Task Anonymous_and_other_tenants_users_are_refused_or_isolated()
    {
        var (factory, _) = await StartAsync();
        using var _f = factory;
        using var anonymous = factory.CreateClient();
        using var tenantB = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-b"]);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync(Url, Batch())).StatusCode);
        // Tenant B holds the permission, but tenant A's branch and student do not exist for it.
        Assert.Equal(HttpStatusCode.NotFound, (await tenantB.PostAsJsonAsync(Url, Batch())).StatusCode);
        Assert.Equal(0, await RecordsAsync());
    }

    [Fact]
    public async Task Access_follows_the_grant_not_the_role_name()
    {
        var (factory, _) = await StartAsync();
        using var _f = factory;
        var warden = fixture.Data.Users["warden-a"];
        using var client = await factory.CreateAuthenticatedClientAsync(warden);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(Url, Batch())).StatusCode);

        // Without its grant row the WARDEN role no longer reaches the endpoint, whatever its name.
        await using (var context = fixture.CreateDbContext())
        {
            await context.RolePermissionGrants.IgnoreQueryFilters()
                .Where(item => item.RoleId == warden.RoleId && item.PermissionCode == Code)
                .ExecuteDeleteAsync();
        }

        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Url, Batch())).StatusCode);
        // The single-mark endpoint is a separate, role-gated route and is untouched.
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = fixture.Data.StudentA.StudentId, IsPresent = true, Remarks = "single" })).StatusCode);
    }

    [Fact]
    public async Task Granting_it_to_a_custom_role_is_refused_and_nothing_is_stored()
    {
        var (factory, _) = await StartAsync();
        using var _f = factory;
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var role = await CreateRoleAsync(admin, "ATTENDANCE_CLERK");

        using var response = await admin.PutAsync($"/api/rbac/roles/{role.RoleId}/permissions/{Code}", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("built-in ADMIN, SUPER_ADMIN and WARDEN", await response.Content.ReadAsStringAsync());
        Assert.Empty(await StoredGrantsAsync(role.RoleId));
        // Another permission is still grantable, so the rule is specific to this one.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{PermissionCodes.ReadFinancialReports}", null)).StatusCode);
        Assert.Equal([PermissionCodes.ReadFinancialReports], await StoredGrantsAsync(role.RoleId));
    }

    [Fact]
    public async Task A_stray_stored_grant_on_a_custom_role_is_ignored_listed_for_cleanup_and_removable()
    {
        var (factory, _) = await StartAsync();
        using var _f = factory;
        var target = fixture.Data.Users["accountant-a"];
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var role = await CreateRoleAsync(admin, "STRAY_HOLDER");
        await InsertGrantAsync(role.RoleId, fixture.Data.TenantA.TenantId);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = target.UserId, RoleId = role.RoleId })).StatusCode);
        using var holder = await factory.CreateAuthenticatedClientAsync(await LoadUserAsync(target.UserId));

        // Ignored in authorization, and not offered as a usable permission.
        Assert.Equal(HttpStatusCode.Forbidden, (await holder.PostAsJsonAsync(Url, Batch())).StatusCode);
        Assert.Equal(0, await RecordsAsync());
        Assert.DoesNotContain(Code, await CodesAsync(holder, "/api/rbac/me/permissions"));
        Assert.DoesNotContain(Code, await CodesAsync(admin, $"/api/rbac/users/{target.UserId}/permissions"));
        // The stored row stays visible on the role, so that an authorized admin can see and clean it up.
        Assert.Contains(Code, await CodesAsync(admin, $"/api/rbac/roles/{role.RoleId}/permissions"));

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{Code}")).StatusCode);
        Assert.Empty(await StoredGrantsAsync(role.RoleId));
        Assert.Equal(HttpStatusCode.Forbidden, (await holder.PostAsJsonAsync(Url, Batch())).StatusCode);
    }

    [Fact]
    public async Task A_tenant_copy_of_a_built_in_role_name_gets_nothing_from_a_stored_grant()
    {
        var (factory, _) = await StartAsync();
        using var _f = factory;
        var target = fixture.Data.Users["accountant-a"];
        long roleId;
        await using (var context = fixture.CreateDbContext())
        {
            var role = new SystemRole
            {
                TenantId = fixture.Data.TenantA.TenantId, RoleCode = "WARDEN", RoleName = "Warden copy",
                IsSystemRole = false, CreatedAt = DateTime.UtcNow
            };
            context.SystemRoles.Add(role);
            await context.SaveChangesAsync();
            roleId = role.RoleId;
            await context.Users.IgnoreQueryFilters().Where(item => item.UserId == target.UserId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.RoleId, roleId));
        }
        await InsertGrantAsync(roleId, fixture.Data.TenantA.TenantId);
        // The authorization rule itself: the tenant copy gets nothing, the shared WARDEN role does.
        await using var verify = fixture.CreateDbContext();
        IRolePermissionRepository permissions = new RolePermissionRepository(verify);
        var warden = fixture.Data.Users["warden-a"];
        Assert.False(await permissions.IsGrantedAsync(target.UserId, target.TenantId, roleId, Code));
        Assert.True(await permissions.IsGrantedAsync(warden.UserId, warden.TenantId, warden.RoleId, Code));
    }
    [Theory]
    [InlineData("ADMIN")]
    [InlineData("SUPER_ADMIN")]
    [InlineData("WARDEN")]
    [InlineData("CUSTOM_WITH_STRAY")]
    public async Task Cloning_never_copies_the_permission_into_a_custom_role(string source)
    {
        var (factory, _) = await StartAsync();
        using var _f = factory;
        using var superAdmin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);
        long sourceId;
        if (source == "CUSTOM_WITH_STRAY")
        {
            var custom = await CreateRoleAsync(superAdmin, "CUSTOM_WITH_STRAY");
            await InsertGrantAsync(custom.RoleId, fixture.Data.TenantA.TenantId);
            sourceId = custom.RoleId;
        }
        else
        {
            await using var context = fixture.CreateDbContext();
            sourceId = (await context.SystemRoles.IgnoreQueryFilters()
                .SingleAsync(item => item.RoleCode == source && item.TenantId == null)).RoleId;
        }
        // The source really holds it (built-in roles) or has the stray row (custom role).
        await using (var verify = fixture.CreateDbContext())
        {
            Assert.True(await verify.RolePermissionGrants.IgnoreQueryFilters()
                .AnyAsync(item => item.RoleId == sourceId && item.PermissionCode == Code));
        }

        using var response = await superAdmin.PostAsJsonAsync($"/api/rbac/roles/{sourceId}/clone",
            new CreateRoleRequest { RoleCode = "CLONED_ROLE", RoleName = "Cloned" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var clone = await response.Content.ReadFromJsonAsync<SystemRole>();
        Assert.NotNull(clone);
        Assert.DoesNotContain(Code, await StoredGrantsAsync(clone.RoleId));
        Assert.Equal(fixture.Data.TenantA.TenantId, clone.TenantId);
        Assert.False(clone.IsSystemRole);
    }

    [Fact]
    public async Task A_holder_of_a_custom_role_cannot_escalate_and_other_tenants_stay_isolated()
    {
        var (factory, _) = await StartAsync();
        using var _f = factory;
        var target = fixture.Data.Users["accountant-a"];
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var role = await CreateRoleAsync(admin, "MANAGER_ONLY");
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{PermissionCodes.ManageRoles}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = target.UserId, RoleId = role.RoleId })).StatusCode);
        using var manager = await factory.CreateAuthenticatedClientAsync(await LoadUserAsync(target.UserId));

        // A role manager cannot hand itself, or any other role, the permission it does not hold.
        Assert.Equal(HttpStatusCode.Conflict, (await manager.PutAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{Code}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.PostAsJsonAsync(Url, Batch())).StatusCode);
        // Tenant B's super admin cannot touch tenant A's role, and a stray row in tenant B gives tenant B nothing.
        using var tenantB = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-b"]);
        Assert.Equal(HttpStatusCode.NotFound, (await tenantB.PutAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{Code}", null)).StatusCode);
        var roleB = await CreateRoleAsync(tenantB, "B_STRAY");
        await InsertGrantAsync(roleB.RoleId, fixture.Data.TenantB.TenantId);
        Assert.Equal(HttpStatusCode.Conflict, (await tenantB.PutAsync(
            $"/api/rbac/roles/{roleB.RoleId}/permissions/{Code}", null)).StatusCode);
        Assert.Equal(0, await RecordsAsync());
    }

    private async Task<SystemRole> CreateRoleAsync(HttpClient client, string code)
    {
        var created = await client.PostAsJsonAsync("/api/rbac/roles",
            new CreateRoleRequest { RoleCode = code, RoleName = code });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<SystemRole>())!;
    }

    private async Task InsertGrantAsync(long roleId, long tenantId)
    {
        await using var context = fixture.CreateDbContext();
        context.RolePermissionGrants.Add(new RolePermissionGrant
        {
            RoleId = roleId, TenantId = tenantId, PermissionCode = Code
        });
        await context.SaveChangesAsync();
    }

    private async Task<List<string>> StoredGrantsAsync(long roleId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.RolePermissionGrants.IgnoreQueryFilters().Where(item => item.RoleId == roleId)
            .Select(item => item.PermissionCode).OrderBy(code => code).ToListAsync();
    }

    private static async Task<List<string>> CodesAsync(HttpClient client, string url)
    {
        using var document = System.Text.Json.JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.EnumerateArray().Select(item => item.GetProperty("code").GetString()!).ToList();
    }
    private object Batch() => new
    {
        BranchId = fixture.Data.StudentA.BranchId,
        Entries = new[] { new { StudentId = fixture.Data.StudentA.StudentId, IsPresent = true, Remarks = "perm" } }
    };

    private async Task<int> RecordsAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.Attendances.IgnoreQueryFilters()
            .CountAsync(item => item.StudentId == fixture.Data.StudentA.StudentId);
    }

    private async Task<(ApiFactory Factory, long HostelId)> StartAsync()
    {
        await fixture.ResetAndSeedAsync();
        var hostel = await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantB.TenantId, fixture.Data.StudentB.BranchId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentB.StudentId);
        return (new ApiFactory(fixture.ConnectionString), hostel);
    }

    private async Task<User> LoadUserAsync(long userId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Users.AsNoTracking().Include(item => item.Role)
            .SingleAsync(item => item.UserId == userId);
    }

    private const string Previous = "20261218094800_AddAttendanceBranchIdentity";
    private const string Migration = "20261218121618_AddAttendanceMarkPermission";

    [Fact]
    public async Task The_migration_adds_one_definition_and_three_grants_without_touching_anything_else()
    {
        var databaseName = $"attendance_mark_{Guid.NewGuid():N}";
        await ExecuteAsync(fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = databaseName, Pooling = false
        }.ConnectionString;
        const string otherGrants =
            """SELECT concat_ws('|', "RoleId", "TenantId", "PermissionCode") FROM "RolePermissionGrants" WHERE "PermissionCode" NOT IN ('attendance.mark', 'attendance.view', 'student.view') ORDER BY 1""";
        const string otherDefinitions =
            """SELECT "Code" FROM "PermissionDefinitions" WHERE "Code" NOT IN ('attendance.mark', 'attendance.view', 'student.view') ORDER BY 1""";
        const string roles =
            """SELECT concat_ws('|', "RoleId", "TenantId", "RoleCode", "IsSystemRole") FROM system_roles ORDER BY 1""";
        const string markGrants = """
            SELECT r."RoleCode" || '|' || coalesce(g."TenantId"::text, 'null') FROM "RolePermissionGrants" g
            JOIN system_roles r ON r."RoleId" = g."RoleId" WHERE g."PermissionCode" = 'attendance.mark' ORDER BY 1
            """;
        try
        {
            await using var context = new HostelDbContext(
                new DbContextOptionsBuilder<HostelDbContext>().UseNpgsql(connectionString).Options);
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync(Previous);
            await ExecuteAsync(connectionString, """
                INSERT INTO system_roles ("TenantId", "RoleCode", "RoleName", "Permissions", "IsSystemRole", "CreatedAt")
                VALUES (NULL, 'SUPER_ADMIN', 's', '', TRUE, now()), (NULL, 'WARDEN', 'w', '', TRUE, now()),
                       (NULL, 'ACCOUNTANT', 'c', '', TRUE, now()), (NULL, 'STUDENT', 't', '', TRUE, now());
                """);
            var rolesBefore = await QueryAsync(connectionString, roles);
            var grantsBefore = await QueryAsync(connectionString, otherGrants);
            var definitionsBefore = await QueryAsync(connectionString, otherDefinitions);
            Assert.Empty(await QueryAsync(connectionString, markGrants));

            await migrator.MigrateAsync();

            Assert.Equal(["ADMIN|null", "SUPER_ADMIN|null", "WARDEN|null"], await QueryAsync(connectionString, markGrants));
            Assert.Equal(rolesBefore, await QueryAsync(connectionString, roles));
            Assert.Equal(grantsBefore, await QueryAsync(connectionString, otherGrants));
            Assert.Equal(definitionsBefore, await QueryAsync(connectionString, otherDefinitions));

            await migrator.MigrateAsync(Previous);
            Assert.Empty(await QueryAsync(connectionString, markGrants));
            Assert.Equal(grantsBefore, await QueryAsync(connectionString, otherGrants));
            Assert.Equal(definitionsBefore, await QueryAsync(connectionString, otherDefinitions));
            await migrator.MigrateAsync();
            Assert.Equal(["ADMIN|null", "SUPER_ADMIN|null", "WARDEN|null"], await QueryAsync(connectionString, markGrants));
        }
        finally
        {
            await ExecuteAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    [Fact]
    public async Task The_migration_is_ordered_directly_after_the_attendance_branch_migration()
    {
        await using var context = fixture.CreateDbContext();
        var migrations = context.GetService<IMigrationsAssembly>().Migrations.Keys.Order(StringComparer.Ordinal).ToList();

        Assert.Equal(Previous, migrations[migrations.IndexOf(Migration) - 1]);
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<List<string>> QueryAsync(string connectionString, string sql)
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
}