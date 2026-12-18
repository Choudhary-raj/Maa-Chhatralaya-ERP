using System.Net;
using System.Net.Http.Json;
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
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// The seven attendance reads are authorized by the attendance.view permission, not role names. The built-in
/// ADMIN, SUPER_ADMIN and WARDEN roles keep the access the old role gate gave them through default grants;
/// nobody else gains any. Routes, responses and tenant isolation are unchanged, and marking is untouched.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class AttendanceViewPermissionTests(PostgresFixture fixture)
{
    private const string Code = "attendance.view";
    private const string Summary = "/api/Attendance/analytics/summary";

    private static readonly string[] ReadRoutes =
    [
        "api/Attendance/student/{studentId:long}",
        "api/Attendance/date/{date}",
        "api/Attendance/analytics/summary",
        "api/Attendance/analytics/range",
        "api/Attendance/pending/branch/{branchId:long}",
        "api/Attendance/analytics/hostel/{hostelId:long}",
        "api/Attendance/analytics/monthly"
    ];

    [Fact]
    public void The_permission_is_named_and_reserved_for_the_built_in_roles()
    {
        Assert.Equal(Code, PermissionCodes.ViewAttendance);
        // WARDEN must hold it, so it is not owner-only; it is reserved for the three built-in roles instead.
        Assert.Contains(Code, PermissionCodes.BuiltInRoleOnlyPermissions);
        Assert.Equal(["ADMIN", "SUPER_ADMIN", "WARDEN"], PermissionCodes.BuiltInRoleOnlyRoleCodes);
        Assert.DoesNotContain(Code, PermissionCodes.OwnerOnlyPermissions);
        Assert.DoesNotContain(Code, PermissionCodes.BuiltInOwnerPermissions);
    }

    [Fact]
    public async Task The_migration_defines_it_and_grants_it_to_exactly_the_three_roles_that_read_today()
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
    public async Task Every_read_route_uses_the_permission_policy_and_no_role_names_while_writes_are_unchanged()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        var provider = factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();
        Assert.NotNull(await provider.GetPolicyAsync(Code));
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>().ToList();

        RouteEndpoint Single(string route, string method) => Assert.Single(endpoints, item =>
            string.Equals(item.RoutePattern.RawText?.TrimStart('/'), route, StringComparison.OrdinalIgnoreCase) &&
            item.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.HttpMethodMetadata>()!.HttpMethods.Contains(method));

        foreach (var route in ReadRoutes)
        {
            var authorize = Single(route, "GET").Metadata.GetOrderedMetadata<IAuthorizeData>();
            Assert.Contains(authorize, item => item.Policy == Code);
            Assert.All(authorize, item => Assert.True(string.IsNullOrEmpty(item.Roles), route));
        }
        // No other attendance GET exists outside the corrections history, which keeps its own permission.
        var otherGets = endpoints.Where(item =>
                item.RoutePattern.RawText!.TrimStart('/').StartsWith("api/Attendance/", StringComparison.OrdinalIgnoreCase) &&
                item.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.HttpMethodMetadata>()!.HttpMethods.Contains("GET") &&
                !ReadRoutes.Contains(item.RoutePattern.RawText!.TrimStart('/'), StringComparer.OrdinalIgnoreCase))
            .ToList();
        var corrections = Assert.Single(otherGets);
        Assert.Contains(corrections.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            item => item.Policy == PermissionCodes.ViewAttendanceCorrections);

        // Writes are untouched: single marking keeps its role gate, bulk marking and corrections their permissions.
        var mark = Single("api/Attendance/mark", "POST").Metadata.GetOrderedMetadata<IAuthorizeData>();
        Assert.Contains(mark, item => item.Roles == "SUPER_ADMIN,ADMIN,WARDEN");
        Assert.DoesNotContain(mark, item => item.Policy == Code);
        Assert.Contains(Single("api/Attendance/mark/bulk", "POST").Metadata.GetOrderedMetadata<IAuthorizeData>(),
            item => item.Policy == PermissionCodes.MarkAttendance);
        Assert.Contains(Single("api/Attendance/{attendanceId:long}/corrections", "POST").Metadata
            .GetOrderedMetadata<IAuthorizeData>(), item => item.Policy == PermissionCodes.CorrectAttendance);
    }

    [Theory]
    [InlineData("superadmin-a", true)]
    [InlineData("admin-a", true)]
    [InlineData("warden-a", true)]
    [InlineData("accountant-a", false)]
    [InlineData("student-a", false)]
    public async Task Access_matches_the_previous_role_gate_and_tenants_stay_isolated(string username, bool allowed)
    {
        var (factory, ids) = await StartAsync();
        using var _f = factory;
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);
        var failures = new List<string>();

        // The probes and statuses the role gate parity test pinned for these routes before the move: a denied
        // role asks about tenant A records, an allowed one about tenant B records it must not see.
        foreach (var (url, safeUrl, allowedStatus) in Probes(ids))
        {
            var target = allowed ? safeUrl : url;
            using var response = await client.GetAsync(target);
            var content = await response.Content.ReadAsStringAsync();
            var expected = allowed ? allowedStatus : HttpStatusCode.Forbidden;
            if (response.StatusCode != expected)
            {
                failures.Add($"GET {target}: expected {(int)expected}, got {(int)response.StatusCode}");
            }
            if (content.Contains("Tenant B", StringComparison.Ordinal))
            {
                failures.Add($"GET {target}: response exposes tenant B data.");
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        if (allowed)
        {
            // And the allowed roles really read their own tenant's data.
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/Attendance/pending/branch/{ids.BranchA}")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/Attendance/analytics/hostel/{ids.HostelA}")).StatusCode);
        }
    }

    [Fact]
    public async Task Anonymous_callers_are_refused()
    {
        var (factory, ids) = await StartAsync();
        using var _f = factory;
        using var anonymous = factory.CreateClient();

        foreach (var (url, _, _) in Probes(ids))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(url)).StatusCode);
        }
    }

    [Fact]
    public async Task Access_follows_the_grant_not_the_role_name_and_marking_is_unaffected()
    {
        var (factory, ids) = await StartAsync();
        using var _f = factory;
        var warden = fixture.Data.Users["warden-a"];
        using var client = await factory.CreateAuthenticatedClientAsync(warden);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Summary)).StatusCode);

        // Without its grant row the WARDEN role no longer reads attendance, whatever its name.
        await SetSharedGrantAsync(warden.RoleId, present: false);
        foreach (var (url, _, _) in Probes(ids))
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);
        }
        Assert.DoesNotContain(Code, await CodesAsync(client, "/api/rbac/me/permissions"));

        // Marking has its own gates and still works: bulk (attendance.mark) and single (role gate).
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/Attendance/mark/bulk", new
        {
            BranchId = fixture.Data.StudentA.BranchId,
            Entries = new[] { new { StudentId = fixture.Data.StudentA.StudentId, IsPresent = true, Remarks = "bulk" } }
        })).StatusCode);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = fixture.Data.StudentA.StudentId, IsPresent = true, Remarks = "single" })).StatusCode);

        // Restoring the grant restores access on the next request, with the same token.
        await SetSharedGrantAsync(warden.RoleId, present: true);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Summary)).StatusCode);
        Assert.Contains(Code, await CodesAsync(client, "/api/rbac/me/permissions"));
    }

    [Fact]
    public async Task Removing_the_read_grant_does_not_touch_the_mark_grant_and_vice_versa()
    {
        var (factory, _) = await StartAsync();
        using var _f = factory;
        var warden = fixture.Data.Users["warden-a"];
        using var client = await factory.CreateAuthenticatedClientAsync(warden);
        await using (var context = fixture.CreateDbContext())
        {
            await context.RolePermissionGrants.IgnoreQueryFilters()
                .Where(item => item.RoleId == warden.RoleId && item.PermissionCode == PermissionCodes.MarkAttendance)
                .ExecuteDeleteAsync();
        }

        // attendance.mark alone never confers reading, and attendance.view alone never confers bulk marking.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Summary)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/Attendance/mark/bulk", new
        {
            BranchId = fixture.Data.StudentA.BranchId,
            Entries = new[] { new { StudentId = fixture.Data.StudentA.StudentId, IsPresent = true, Remarks = "bulk" } }
        })).StatusCode);
    }

    [Fact]
    public async Task Granting_it_to_a_custom_role_is_refused_and_nothing_is_stored()
    {
        var (factory, _) = await StartAsync();
        using var _f = factory;
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var role = await CreateRoleAsync(admin, "ATTENDANCE_VIEWER");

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
        var role = await CreateRoleAsync(admin, "STRAY_VIEWER");
        await InsertGrantAsync(role.RoleId, fixture.Data.TenantA.TenantId);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = target.UserId, RoleId = role.RoleId })).StatusCode);
        using var holder = await factory.CreateAuthenticatedClientAsync(await LoadUserAsync(target.UserId));

        // Ignored in authorization, and not offered as a usable permission.
        Assert.Equal(HttpStatusCode.Forbidden, (await holder.GetAsync(Summary)).StatusCode);
        Assert.DoesNotContain(Code, await CodesAsync(holder, "/api/rbac/me/permissions"));
        Assert.DoesNotContain(Code, await CodesAsync(admin, $"/api/rbac/users/{target.UserId}/permissions"));
        // The stored row stays visible on the role, so that an authorized admin can see and clean it up.
        Assert.Contains(Code, await CodesAsync(admin, $"/api/rbac/roles/{role.RoleId}/permissions"));

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{Code}")).StatusCode);
        Assert.Empty(await StoredGrantsAsync(role.RoleId));
        Assert.Equal(HttpStatusCode.Forbidden, (await holder.GetAsync(Summary)).StatusCode);
    }

    [Fact]
    public async Task A_tenant_copy_of_a_built_in_role_name_gets_nothing_from_a_stored_grant()
    {
        await StartAsync();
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
        await using (var verify = fixture.CreateDbContext())
        {
            Assert.True(await verify.RolePermissionGrants.IgnoreQueryFilters()
                .AnyAsync(item => item.RoleId == sourceId && item.PermissionCode == Code));
        }

        using var response = await superAdmin.PostAsJsonAsync($"/api/rbac/roles/{sourceId}/clone",
            new CreateRoleRequest { RoleCode = "CLONED_VIEWER", RoleName = "Cloned" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var clone = await response.Content.ReadFromJsonAsync<SystemRole>();
        Assert.NotNull(clone);
        Assert.DoesNotContain(Code, await StoredGrantsAsync(clone.RoleId));
        Assert.Equal(fixture.Data.TenantA.TenantId, clone.TenantId);
        Assert.False(clone.IsSystemRole);
    }

    [Fact]
    public async Task A_role_manager_cannot_escalate_and_other_tenants_stay_isolated()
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

        Assert.Equal(HttpStatusCode.Conflict, (await manager.PutAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{Code}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync(Summary)).StatusCode);
        using var tenantB = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-b"]);
        Assert.Equal(HttpStatusCode.NotFound, (await tenantB.PutAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{Code}", null)).StatusCode);
        var roleB = await CreateRoleAsync(tenantB, "B_STRAY");
        await InsertGrantAsync(roleB.RoleId, fixture.Data.TenantB.TenantId);
        Assert.Equal(HttpStatusCode.Conflict, (await tenantB.PutAsync(
            $"/api/rbac/roles/{roleB.RoleId}/permissions/{Code}", null)).StatusCode);
    }

    private const string Previous = "20261218121618_AddAttendanceMarkPermission";
    private const string Migration = "20261218161329_AddAttendanceViewPermission";

    [Fact]
    public async Task The_migration_adds_one_definition_and_three_grants_is_rerunnable_and_reverts_cleanly()
    {
        var databaseName = $"attendance_view_{Guid.NewGuid():N}";
        await ExecuteAsync(fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = databaseName, Pooling = false
        }.ConnectionString;
        const string otherGrants =
            """SELECT concat_ws('|', "RoleId", "TenantId", "PermissionCode") FROM "RolePermissionGrants" WHERE "PermissionCode" <> 'attendance.view' ORDER BY 1""";
        const string otherDefinitions =
            """SELECT "Code" FROM "PermissionDefinitions" WHERE "Code" <> 'attendance.view' ORDER BY 1""";
        const string roles =
            """SELECT concat_ws('|', "RoleId", "TenantId", "RoleCode", "IsSystemRole") FROM system_roles ORDER BY 1""";
        const string viewGrants = """
            SELECT r."RoleCode" || '|' || coalesce(g."TenantId"::text, 'null') FROM "RolePermissionGrants" g
            JOIN system_roles r ON r."RoleId" = g."RoleId" WHERE g."PermissionCode" = 'attendance.view' ORDER BY 1
            """;
        const string viewDefinitions = """SELECT "Code" FROM "PermissionDefinitions" WHERE "Code" = 'attendance.view'""";
        try
        {
            await using var context = new HostelDbContext(
                new DbContextOptionsBuilder<HostelDbContext>().UseNpgsql(connectionString).Options);
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync(Previous);
            // Shared roles, plus a custom tenant role and a tenant copy of a built-in name, which must get nothing.
            await ExecuteAsync(connectionString, """
                INSERT INTO system_roles ("TenantId", "RoleCode", "RoleName", "Permissions", "IsSystemRole", "CreatedAt")
                VALUES (NULL, 'SUPER_ADMIN', 's', '', TRUE, now()), (NULL, 'WARDEN', 'w', '', TRUE, now()),
                       (NULL, 'ACCOUNTANT', 'c', '', TRUE, now()), (NULL, 'STUDENT', 't', '', TRUE, now()),
                       (9001, 'CLERK', 'k', '', FALSE, now()),
                       (9001, 'WARDEN', 'copy', '', FALSE, now());
                """);
            var rolesBefore = await QueryAsync(connectionString, roles);
            var grantsBefore = await QueryAsync(connectionString, otherGrants);
            var definitionsBefore = await QueryAsync(connectionString, otherDefinitions);
            Assert.Empty(await QueryAsync(connectionString, viewGrants));
            Assert.Empty(await QueryAsync(connectionString, viewDefinitions));

            await migrator.MigrateAsync(Migration);

            var expected = new[] { "ADMIN|null", "SUPER_ADMIN|null", "WARDEN|null" };
            Assert.Equal(expected, await QueryAsync(connectionString, viewGrants));
            Assert.Equal([Code], await QueryAsync(connectionString, viewDefinitions));
            Assert.Equal(rolesBefore, await QueryAsync(connectionString, roles));
            Assert.Equal(grantsBefore, await QueryAsync(connectionString, otherGrants));
            Assert.Equal(definitionsBefore, await QueryAsync(connectionString, otherDefinitions));

            // Rerunning the migration's own SQL is harmless: no duplicate definition or grant.
            foreach (var sql in context.GetService<IMigrationsSqlGenerator>()
                         .Generate(MigrationOperations(context, up: true)).Select(command => command.CommandText))
            {
                await ExecuteAsync(connectionString, sql);
            }
            Assert.Equal(expected, await QueryAsync(connectionString, viewGrants));
            Assert.Equal([Code], await QueryAsync(connectionString, viewDefinitions));

            await migrator.MigrateAsync(Previous);
            Assert.Empty(await QueryAsync(connectionString, viewGrants));
            Assert.Empty(await QueryAsync(connectionString, viewDefinitions));
            Assert.Equal(rolesBefore, await QueryAsync(connectionString, roles));
            Assert.Equal(grantsBefore, await QueryAsync(connectionString, otherGrants));
            Assert.Equal(definitionsBefore, await QueryAsync(connectionString, otherDefinitions));

            await migrator.MigrateAsync();
            Assert.Equal(expected, await QueryAsync(connectionString, viewGrants));
        }
        finally
        {
            await ExecuteAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    [Fact]
    public async Task The_migration_is_ordered_directly_after_the_attendance_mark_migration_and_changes_no_model()
    {
        await using var context = fixture.CreateDbContext();
        var assembly = context.GetService<IMigrationsAssembly>();
        var migrations = assembly.Migrations.Keys.Order(StringComparer.Ordinal).ToList();

        Assert.Equal(Previous, migrations[migrations.IndexOf(Migration) - 1]);
        // A data-only migration: its operations are SQL only, so the EF model and schema are untouched.
        var migration = assembly.CreateMigration(assembly.Migrations[Migration], context.Database.ProviderName!);
        Assert.All(migration.UpOperations, operation => Assert.IsType<SqlOperation>(operation));
        Assert.All(migration.DownOperations, operation => Assert.IsType<SqlOperation>(operation));
    }

    private static IReadOnlyList<MigrationOperation> MigrationOperations(HostelDbContext context, bool up)
    {
        var assembly = context.GetService<IMigrationsAssembly>();
        var migration = assembly.CreateMigration(assembly.Migrations[Migration], context.Database.ProviderName!);
        return up ? migration.UpOperations : migration.DownOperations;
    }

    private record Ids(long HostelA, long HostelB, long BranchA, long BranchB);

    private IEnumerable<(string Url, string SafeUrl, HttpStatusCode Allowed)> Probes(Ids ids)
    {
        var (studentA, studentB) = (fixture.Data.StudentA.StudentId, fixture.Data.StudentB.StudentId);
        yield return ($"/api/Attendance/student/{studentA}", $"/api/Attendance/student/{studentB}", HttpStatusCode.OK);
        yield return ("/api/Attendance/date/2026-01-01", "/api/Attendance/date/2026-01-01", HttpStatusCode.OK);
        yield return (Summary, Summary, HttpStatusCode.OK);
        yield return ("/api/Attendance/analytics/range?fromDate=2026-01-01&toDate=2026-01-31",
            "/api/Attendance/analytics/range?fromDate=2026-01-01&toDate=2026-01-31", HttpStatusCode.OK);
        yield return ("/api/Attendance/analytics/monthly?month=1&year=2026",
            "/api/Attendance/analytics/monthly?month=1&year=2026", HttpStatusCode.OK);
        yield return ($"/api/Attendance/analytics/hostel/{ids.HostelA}",
            $"/api/Attendance/analytics/hostel/{ids.HostelB}", HttpStatusCode.NotFound);
        yield return ($"/api/Attendance/pending/branch/{ids.BranchA}",
            $"/api/Attendance/pending/branch/{ids.BranchB}", HttpStatusCode.NotFound);
    }

    private async Task<(ApiFactory Factory, Ids Ids)> StartAsync()
    {
        await fixture.ResetAndSeedAsync();
        var (branchA, branchB) = (fixture.Data.StudentA.BranchId, fixture.Data.StudentB.BranchId);
        var hostelA = await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, branchA);
        var hostelB = await fixture.LinkBranchToHostelAsync(fixture.Data.TenantB.TenantId, branchB);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentB.StudentId);
        return (new ApiFactory(fixture.ConnectionString), new Ids(hostelA, hostelB, branchA, branchB));
    }

    private async Task SetSharedGrantAsync(long roleId, bool present)
    {
        await using var context = fixture.CreateDbContext();
        if (present)
        {
            context.RolePermissionGrants.Add(new RolePermissionGrant { RoleId = roleId, PermissionCode = Code });
            await context.SaveChangesAsync();
        }
        else
        {
            await context.RolePermissionGrants.IgnoreQueryFilters()
                .Where(item => item.RoleId == roleId && item.PermissionCode == Code)
                .ExecuteDeleteAsync();
        }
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

    private async Task<User> LoadUserAsync(long userId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Users.AsNoTracking().Include(item => item.Role)
            .SingleAsync(item => item.UserId == userId);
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
