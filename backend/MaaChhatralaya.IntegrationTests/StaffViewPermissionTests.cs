using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.Rbac;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// GET /api/staff is the first endpoint migrated from role names to a permission. Until Hostel/Branch
/// scope is enforced only the built-in ADMIN and SUPER_ADMIN roles may hold it, so no stored grant,
/// RBAC call or clone can confer it on anyone else.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class StaffViewPermissionTests(PostgresFixture fixture)
{
    private const string Code = "staff.view";
    private const string Previous = "20261218054418_AddUserAccessScopes";
    private const string Migration = "20261218080407_AddStaffViewPermission";

    [Fact]
    public void The_permission_is_named_as_approved_and_reserved_for_owner_roles()
    {
        Assert.Equal(Code, PermissionCodes.ViewStaff);
        Assert.Contains(PermissionCodes.ViewStaff, PermissionCodes.BuiltInOwnerPermissions);
        Assert.Contains(PermissionCodes.ViewStaff, PermissionCodes.OwnerOnlyPermissions);
        // Existing permissions are neither added to nor removed from the reserved list.
        Assert.Equal([PermissionCodes.ViewStaff], PermissionCodes.OwnerOnlyPermissions);
        Assert.Equal(
            [PermissionCodes.CorrectAttendance, PermissionCodes.ViewAttendanceCorrections, PermissionCodes.ViewStaff],
            PermissionCodes.BuiltInOwnerPermissions);
    }

    [Fact]
    public async Task Only_the_staff_list_moved_to_the_permission_and_every_other_staff_route_keeps_its_roles()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        var provider = factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();
        Assert.NotNull(await provider.GetPolicyAsync(Code));

        var staffRoutes = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(item => item.RoutePattern.RawText!.TrimStart('/')
                .StartsWith("api/staff", StringComparison.OrdinalIgnoreCase))
            .ToList();
        Assert.Equal(4, staffRoutes.Count);

        foreach (var endpoint in staffRoutes)
        {
            var methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods;
            var data = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
            var isList = methods.Contains("GET");
            if (isList)
            {
                Assert.Contains(data, item => item.Policy == Code);
                Assert.DoesNotContain(data, item => !string.IsNullOrEmpty(item.Roles));
            }
            else
            {
                Assert.Contains(data, item => item.Roles == "SUPER_ADMIN,ADMIN");
                Assert.DoesNotContain(data, item => item.Policy == Code);
            }
        }
    }

    [Theory]
    [InlineData("superadmin-a", true)]
    [InlineData("superadmin-a", false)]
    [InlineData("admin-a", true)]
    [InlineData("admin-a", false)]
    public async Task Owner_roles_read_only_their_own_tenants_staff_with_or_without_grant_rows(
        string username, bool ownerRows)
    {
        using var factory = await StartAsync(ownerRows);
        await SeedStaffAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);

        var (status, names) = await ListAsync(client);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(["Alpha A", "Alpha A2"], names.Order(StringComparer.Ordinal));

        using var other = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-b"]);
        var (otherStatus, otherNames) = await ListAsync(other);
        Assert.Equal(HttpStatusCode.OK, otherStatus);
        Assert.Equal(["Beta B"], otherNames);
    }

    [Theory]
    [InlineData("warden-a")]
    [InlineData("accountant-a")]
    [InlineData("student-a")]
    public async Task Other_system_roles_stay_denied_even_with_a_stray_grant_row(string username)
    {
        using var factory = await StartAsync(ownerRows: true);
        await SeedStaffAsync();
        var user = fixture.Data.Users[username];
        using var client = await factory.CreateAuthenticatedClientAsync(user);
        Assert.Equal(HttpStatusCode.Forbidden, (await ListAsync(client)).Status);

        await using (var context = fixture.CreateDbContext())
        {
            context.RolePermissionGrants.Add(new RolePermissionGrant { RoleId = user.RoleId, PermissionCode = Code });
            await context.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await ListAsync(client)).Status);
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/staff")).StatusCode);
    }

    [Theory]
    [InlineData("SHIFT_LEAD", true, false)]
    [InlineData("ADMIN", true, true)]
    [InlineData("SUPER_ADMIN", false, false)]
    [InlineData("ADMIN", false, false)]
    public async Task Custom_and_look_alike_roles_are_denied_even_with_the_grant_in_every_form(
        string roleCode, bool tenantScoped, bool isSystem)
    {
        using var factory = await StartAsync(ownerRows: true);
        await SeedStaffAsync();
        var staff = await ReassignWardenAsync(roleCode, tenantScoped ? fixture.Data.TenantA.TenantId : null, isSystem);
        if (roleCode == "SHIFT_LEAD")
        {
            // The token service refuses the look-alike roles, so only the custom role can call the API.
            using var client = await factory.CreateAuthenticatedClientAsync(staff);
            Assert.Equal(HttpStatusCode.Forbidden, (await ListAsync(client)).Status);
        }

        await using var context = fixture.CreateDbContext();
        IRolePermissionRepository permissions = new RolePermissionRepository(context);
        Assert.False(await permissions.IsGrantedAsync(staff.UserId, staff.TenantId, staff.RoleId, Code));
        var listed = await ListedAsync(factory, fixture.Data.Users["admin-a"], $"/api/rbac/users/{staff.UserId}/permissions");
        Assert.DoesNotContain(Code, listed);
    }

    [Fact]
    public async Task A_custom_role_with_the_grant_cannot_use_the_other_staff_routes_either()
    {
        using var factory = await StartAsync(ownerRows: true);
        var staff = await ReassignWardenAsync("SHIFT_LEAD", fixture.Data.TenantA.TenantId, isSystem: false);
        using var client = await factory.CreateAuthenticatedClientAsync(staff);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/staff", new { fullName = "Nope" })).StatusCode);
        await using var context = fixture.CreateDbContext();
        Assert.Empty(await context.Staff.IgnoreQueryFilters().ToListAsync());
    }

    [Fact]
    public async Task The_built_in_rule_needs_an_active_owner_of_the_same_tenant_and_ignores_stored_rows()
    {
        await StartAsync(ownerRows: false);
        await using var context = fixture.CreateDbContext();
        IRolePermissionRepository permissions = new RolePermissionRepository(context);
        var admin = fixture.Data.Users["admin-a"];
        Task<bool> Granted(long? tenantId = null) =>
            permissions.IsGrantedAsync(admin.UserId, tenantId ?? admin.TenantId, admin.RoleId, Code);

        Assert.True(await Granted());
        Assert.False(await Granted(fixture.Data.TenantB.TenantId));
        await context.Users.IgnoreQueryFilters().Where(item => item.UserId == admin.UserId)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
        Assert.False(await Granted());
    }

    [Theory]
    [InlineData("superadmin-a")]
    [InlineData("admin-a")]
    public async Task Rbac_refuses_to_grant_the_permission_to_a_custom_role_without_writing_anything(string actor)
    {
        using var factory = await StartAsync(ownerRows: true);
        using var owner = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[actor]);
        var role = await CreateRoleAsync(owner, "STAFF_LOOKUP");

        Assert.Equal(HttpStatusCode.Conflict,
            (await owner.PutAsync($"/api/rbac/roles/{role.RoleId}/permissions/{Code}", null)).StatusCode);

        // The same call still works for an ordinary permission, so only this code is reserved.
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{PermissionCodes.ReadFinancialReports}", null)).StatusCode);
        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.RolePermissionGrants.IgnoreQueryFilters().AnyAsync(
            item => item.RoleId == role.RoleId && item.PermissionCode == Code));
        Assert.False(await verify.AuditLogs.IgnoreQueryFilters().AnyAsync(item =>
            item.ActionName == "GrantPermission" && item.EntityId == role.RoleId && item.Description.Contains(Code)));
        Assert.True(await verify.AuditLogs.IgnoreQueryFilters().AnyAsync(item =>
            item.ActionName == "GrantPermission" && item.EntityId == role.RoleId));
    }

    [Fact]
    public async Task Another_tenants_roles_and_built_in_roles_cannot_be_given_the_permission_either()
    {
        using var factory = await StartAsync(ownerRows: true);
        using var owner = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);
        var role = await CreateRoleAsync(owner, "STAFF_LOOKUP");
        using var foreign = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-b"]);

        // Another tenant can neither see nor change the role, and a built-in role stays read-only.
        Assert.Equal(HttpStatusCode.NotFound,
            (await foreign.PutAsync($"/api/rbac/roles/{role.RoleId}/permissions/{Code}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsync(
            $"/api/rbac/roles/{fixture.Data.Users["admin-a"].RoleId}/permissions/{Code}", null)).StatusCode);
        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.RolePermissionGrants.IgnoreQueryFilters().AnyAsync(
            item => item.RoleId == role.RoleId && item.PermissionCode == Code));
    }

    [Fact]
    public async Task Cloning_an_owner_role_copies_every_permission_except_the_reserved_one()
    {
        using var factory = await StartAsync(ownerRows: true);
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var sourceRoleId = fixture.Data.Users["admin-a"].RoleId;

        var response = await admin.PostAsJsonAsync($"/api/rbac/roles/{sourceRoleId}/clone",
            new CreateRoleRequest { RoleCode = "ADMIN_COPY", RoleName = "Admin Copy" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var role = (await response.Content.ReadFromJsonAsync<SystemRole>())!;
        var listed = await ListedAsync(admin, $"/api/rbac/roles/{role.RoleId}/permissions");
        Assert.DoesNotContain(Code, listed);
        Assert.Contains(PermissionCodes.ReadFinancialReports, listed);
        Assert.Contains(PermissionCodes.ManageRoles, listed);
        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.RolePermissionGrants.IgnoreQueryFilters().AnyAsync(
            item => item.RoleId == role.RoleId && item.PermissionCode == Code));
        var audit = await verify.AuditLogs.IgnoreQueryFilters().SingleAsync(item =>
            item.ActionName == "CloneRole" && item.EntityId == role.RoleId);
        Assert.DoesNotContain(Code, audit.Description);

        // A user moved to the clone is denied the list.
        var target = fixture.Data.Users["accountant-a"];
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { target.UserId, role.RoleId })).StatusCode);
        target.RoleId = role.RoleId;
        target.Role = role;
        using var clone = await factory.CreateAuthenticatedClientAsync(target);
        Assert.Equal(HttpStatusCode.Forbidden, (await ListAsync(clone)).Status);
    }

    [Fact]
    public async Task A_stray_row_on_a_custom_role_is_not_effective_stays_visible_and_can_be_revoked()
    {
        using var factory = await StartAsync(ownerRows: true);
        var staff = await ReassignWardenAsync("SHIFT_LEAD", fixture.Data.TenantA.TenantId, isSystem: false);
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        Assert.DoesNotContain(Code, await ListedAsync(admin, $"/api/rbac/users/{staff.UserId}/permissions"));
        Assert.Contains(Code, await ListedAsync(admin, $"/api/rbac/roles/{staff.RoleId}/permissions"));

        Assert.Equal(HttpStatusCode.NoContent,
            (await admin.DeleteAsync($"/api/rbac/roles/{staff.RoleId}/permissions/{Code}")).StatusCode);
        Assert.DoesNotContain(Code, await ListedAsync(admin, $"/api/rbac/roles/{staff.RoleId}/permissions"));
        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.RolePermissionGrants.IgnoreQueryFilters().AnyAsync(
            item => item.RoleId == staff.RoleId && item.PermissionCode == Code));
    }

    [Theory]
    [InlineData("superadmin-a", true)]
    [InlineData("admin-a", true)]
    [InlineData("warden-a", false)]
    [InlineData("accountant-a", false)]
    [InlineData("student-a", false)]
    public async Task Effective_permissions_list_the_permission_for_owner_roles_only(string username, bool listed)
    {
        using var factory = await StartAsync(ownerRows: false);
        var user = fixture.Data.Users[username];
        await using (var context = fixture.CreateDbContext())
        {
            context.RolePermissionGrants.Add(new RolePermissionGrant { RoleId = user.RoleId, PermissionCode = Code });
            await context.SaveChangesAsync();
        }
        using var client = await factory.CreateAuthenticatedClientAsync(user);

        var own = await ListedAsync(client, "/api/rbac/me/permissions");

        Assert.Equal(listed, own.Contains(Code));
        Assert.Equal(listed ? HttpStatusCode.OK : HttpStatusCode.Forbidden, (await ListAsync(client)).Status);
    }

    [Fact]
    public async Task The_migration_adds_one_definition_and_owner_grants_without_touching_anything_else()
    {
        var databaseName = $"staff_view_{Guid.NewGuid():N}";
        await ExecuteAsync(fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = databaseName, Pooling = false
        }.ConnectionString;
        const string allGrants =
            """SELECT concat_ws('|', "RoleId", "TenantId", "PermissionCode") FROM "RolePermissionGrants" WHERE "PermissionCode" NOT IN ('staff.view', 'attendance.mark', 'attendance.view', 'student.view') ORDER BY 1""";
        const string allRoles =
            """SELECT concat_ws('|', "RoleId", "TenantId", "RoleCode", "RoleName", "IsSystemRole") FROM system_roles ORDER BY 1""";
        const string allDefinitions =
            """SELECT "Code" FROM "PermissionDefinitions" WHERE "Code" NOT IN ('staff.view', 'attendance.mark', 'attendance.view', 'student.view') ORDER BY 1""";
        const string staffGrants = """
            SELECT r."RoleCode" || '|' || coalesce(g."TenantId"::text, 'null') FROM "RolePermissionGrants" g
            JOIN system_roles r ON r."RoleId" = g."RoleId" WHERE g."PermissionCode" = 'staff.view' ORDER BY 1
            """;
        try
        {
            await using var context = new HostelDbContext(
                new DbContextOptionsBuilder<HostelDbContext>().UseNpgsql(connectionString).Options);
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync(Previous);
            // The built-in ADMIN role already exists here: an earlier migration provisions it.
            await ExecuteAsync(connectionString, """
                INSERT INTO system_roles ("TenantId", "RoleCode", "RoleName", "Permissions", "IsSystemRole", "CreatedAt")
                VALUES (NULL, 'SUPER_ADMIN', 's', '', TRUE, now()),
                       (NULL, 'WARDEN', 'w', '', TRUE, now()), (NULL, 'ACCOUNTANT', 'c', '', TRUE, now());
                INSERT INTO "RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
                SELECT "RoleId", NULL, 'structure.view' FROM system_roles WHERE "RoleCode" IN ('WARDEN', 'SUPER_ADMIN');
                """);
            var roles = await QueryAsync(connectionString, allRoles);
            var grants = await QueryAsync(connectionString, allGrants);
            var definitions = await QueryAsync(connectionString, allDefinitions);
            Assert.Empty(await QueryAsync(connectionString, staffGrants));

            await migrator.MigrateAsync();

            Assert.Equal(["staff.view"], await QueryAsync(connectionString,
                """SELECT "Code" FROM "PermissionDefinitions" WHERE "Code" = 'staff.view'"""));
            Assert.Equal(["ADMIN|null", "SUPER_ADMIN|null"], await QueryAsync(connectionString, staffGrants));
            Assert.Equal(roles, await QueryAsync(connectionString, allRoles));
            Assert.Equal(grants, await QueryAsync(connectionString, allGrants));
            Assert.Equal(definitions, await QueryAsync(connectionString, allDefinitions));

            // Rolling back removes only what this migration added, and applying it again is clean.
            await migrator.MigrateAsync(Previous);
            Assert.Empty(await QueryAsync(connectionString, staffGrants));
            Assert.Empty(await QueryAsync(connectionString,
                """SELECT "Code" FROM "PermissionDefinitions" WHERE "Code" = 'staff.view'"""));
            Assert.Equal(roles, await QueryAsync(connectionString, allRoles));
            Assert.Equal(grants, await QueryAsync(connectionString, allGrants));
            Assert.Equal(definitions, await QueryAsync(connectionString, allDefinitions));
            await migrator.MigrateAsync();
            Assert.Equal(["ADMIN|null", "SUPER_ADMIN|null"], await QueryAsync(connectionString, staffGrants));
            Assert.Equal(grants, await QueryAsync(connectionString, allGrants));
        }
        finally
        {
            await ExecuteAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    [Fact]
    public async Task The_migration_is_named_and_ordered_after_the_access_scope_migration()
    {
        await using var context = fixture.CreateDbContext();
        var migrations = context.GetService<IMigrationsAssembly>().Migrations.Keys.Order(StringComparer.Ordinal).ToList();

        Assert.Contains(Migration, migrations);
        Assert.True(string.CompareOrdinal(Migration, Previous) > 0);
        Assert.Equal(Previous, migrations[migrations.IndexOf(Migration) - 1]);
    }

    /// <summary>The test reset removes what migrations inserted, so restore the definition and, optionally, owner rows.</summary>
    private async Task<ApiFactory> StartAsync(bool ownerRows)
    {
        await fixture.ResetAndSeedAsync();
        await using (var context = fixture.CreateDbContext())
        {
            context.PermissionDefinitions.Add(new PermissionDefinition
            {
                Code = Code, Description = "View staff", CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
            if (ownerRows)
            {
                var owners = await context.SystemRoles
                    .Where(role => role.RoleCode == "ADMIN" || role.RoleCode == "SUPER_ADMIN").ToListAsync();
                context.RolePermissionGrants.AddRange(owners.Select(role =>
                    new RolePermissionGrant { RoleId = role.RoleId, PermissionCode = Code }));
                await context.SaveChangesAsync();
            }
        }
        return new ApiFactory(fixture.ConnectionString);
    }

    private async Task SeedStaffAsync()
    {
        foreach (var (tenantId, code, name) in new[]
        {
            (fixture.Data.TenantA.TenantId, "E-A1", "Alpha A"),
            (fixture.Data.TenantA.TenantId, "E-A2", "Alpha A2"),
            (fixture.Data.TenantB.TenantId, "E-B1", "Beta B")
        })
        {
            await using var context = fixture.CreateDbContextForTenant(tenantId);
            context.Staff.Add(new Staff { TenantId = tenantId, EmployeeCode = code, FullName = name });
            await context.SaveChangesAsync();
        }
    }

    /// <summary>Moves warden-a to a new role that holds the permission as a stored grant row.</summary>
    private async Task<User> ReassignWardenAsync(string roleCode, long? tenantId, bool isSystem)
    {
        await using var context = fixture.CreateDbContext();
        var role = new SystemRole
        {
            TenantId = tenantId, RoleCode = roleCode, RoleName = roleCode,
            IsSystemRole = isSystem, CreatedAt = DateTime.UtcNow
        };
        context.SystemRoles.Add(role);
        await context.SaveChangesAsync();
        context.RolePermissionGrants.Add(new RolePermissionGrant
        {
            TenantId = tenantId, RoleId = role.RoleId, PermissionCode = Code
        });
        var staff = await context.Users.IgnoreQueryFilters()
            .SingleAsync(item => item.UserId == fixture.Data.Users["warden-a"].UserId);
        staff.RoleId = role.RoleId;
        await context.SaveChangesAsync();
        staff.Role = role;
        return staff;
    }

    private static async Task<(HttpStatusCode Status, List<string> Names)> ListAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/staff");
        if (response.StatusCode != HttpStatusCode.OK)
        {
            return (response.StatusCode, []);
        }
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (response.StatusCode, body.GetProperty("data").EnumerateArray()
            .Select(item => item.GetProperty("fullName").GetString()!).ToList());
    }

    private static async Task<SystemRole> CreateRoleAsync(HttpClient client, string roleCode)
    {
        var response = await client.PostAsJsonAsync("/api/rbac/roles",
            new CreateRoleRequest { RoleCode = roleCode, RoleName = roleCode });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<SystemRole>())!;
    }

    private static async Task<List<string>> ListedAsync(HttpClient client, string url)
    {
        using var json = JsonDocument.Parse(await client.GetStringAsync(url));
        return json.RootElement.EnumerateArray().Select(item => item.GetProperty("code").GetString()!).ToList();
    }

    private static async Task<List<string>> ListedAsync(ApiFactory factory, User user, string url)
    {
        using var client = await factory.CreateAuthenticatedClientAsync(user);
        return await ListedAsync(client, url);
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
