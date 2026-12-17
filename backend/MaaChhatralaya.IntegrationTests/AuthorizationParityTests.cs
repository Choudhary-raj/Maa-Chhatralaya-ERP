using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.Rbac;
using MaaChhatralaya.Application.DTOs.Subscriptions;
using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Pins the CURRENT authorization behaviour (role-name gates, permission policies,
/// RBAC delegation limits and tenant isolation) so later RBAC work can be checked
/// for parity. Expectations describe existing behaviour, not proposed permissions.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class AuthorizationParityTests(PostgresFixture fixture)
{
    private static readonly string[] SuperAdminOnlyReads =
    {
        "/api/AuditLog/recent",
        "/api/Role",
        "/api/Tenant",
        "/api/Report/students",
        "/api/Report/occupancy",
        "/api/Report/complaints",
        "/api/Report/attendance",
        "/api/User/admin-test",
        "/api/subscriptions/plans"
    };

    private static readonly string[] FinancialReportReads =
    {
        "/api/Report/fees",
        "/api/Report/defaulters",
        "/api/Report/branch-outstanding",
        "/api/Dashboard/summary",
        "/api/Dashboard/outstanding-fees"
    };

    private static readonly string[] TenantOwnerReads =
    {
        "/api/subscriptions/current",
        "/api/subscriptions/limits",
        "/api/subscriptions/usage",
        "/api/staff"
    };

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.Forbidden)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Super_admin_only_platform_reads_enforce_role_matrix(
        string username, HttpStatusCode expected)
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);

        foreach (var path in SuperAdminOnlyReads.Append(
            $"/api/subscriptions/tenants/{fixture.Data.TenantA.TenantId}"))
        {
            await AssertStatusAsync(client, HttpMethod.Get, path, expected);
        }
    }

    [Theory]
    [InlineData("admin-a")]
    [InlineData("warden-a")]
    [InlineData("accountant-a")]
    [InlineData("student-a")]
    public async Task Super_admin_only_platform_mutations_are_denied_without_side_effects(
        string username)
    {
        await fixture.ResetAndSeedAsync();
        var tenantA = fixture.Data.TenantA.TenantId;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/Tenant", new
        {
            TenantCode = "PARITY-T",
            OrganizationName = "Parity Tenant",
            BusinessMode = "Hostel"
        })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/subscriptions/plans", new
        {
            Code = "PARITY",
            Name = "Parity",
            MonthlyPrice = 1m,
            Currency = "INR"
        })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(
            $"/api/subscriptions/tenants/{tenantA}/suspend", new { Reason = "parity" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(
            "/api/rbac/permissions",
            new CreatePermissionRequest { Code = "parity.denied", Description = "Denied" })).StatusCode);

        await using var verify = fixture.CreateDbContext();
        Assert.Equal(2, await verify.Tenants.IgnoreQueryFilters().CountAsync());
        Assert.Equal(3, await verify.SubscriptionPlans.IgnoreQueryFilters().CountAsync());
        Assert.False(await verify.PermissionDefinitions.AnyAsync(item => item.Code == "parity.denied"));
        var subscription = await verify.TenantSubscriptions.IgnoreQueryFilters()
            .SingleAsync(item => item.TenantId == tenantA);
        Assert.Equal(SubscriptionStatuses.Unassigned, subscription.Status);
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Financial_report_permission_policy_follows_seeded_grants(
        string username, HttpStatusCode expected)
    {
        // Only ADMIN and SUPER_ADMIN hold finance.reports.read in the current seed;
        // ACCOUNTANT is denied despite its finance role name.
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);

        foreach (var path in FinancialReportReads)
        {
            await AssertStatusAsync(client, HttpMethod.Get, path, expected);
        }
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Tenant_owner_reads_enforce_role_matrix(
        string username, HttpStatusCode expected)
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);

        foreach (var path in TenantOwnerReads)
        {
            await AssertStatusAsync(client, HttpMethod.Get, path, expected);
        }
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Fee_structure_mutations_enforce_role_matrix(
        string username, HttpStatusCode expected)
    {
        await fixture.ResetAndSeedAsync();
        var structure = fixture.Data.FeeStructureA;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);

        Assert.Equal(expected, (await client.PostAsJsonAsync("/api/FeeStructure", new
        {
            Name = "Parity Fees", HostelFee = 10m, MessFee = 20m, SecurityFee = 30m
        })).StatusCode);
        Assert.Equal(expected, (await client.GetAsync($"/api/FeeStructure/{structure.Id}")).StatusCode);
        Assert.Equal(expected, (await client.PutAsJsonAsync($"/api/FeeStructure/{structure.Id}", new
        {
            Name = "Parity Updated", HostelFee = 701m, MessFee = 201m, SecurityFee = 101m
        })).StatusCode);
        Assert.Equal(expected,
            (await client.PatchAsync($"/api/FeeStructure/{structure.Id}/deactivate", null)).StatusCode);

        if (expected == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.GetAsync($"/api/FeeStructure/{fixture.Data.FeeStructureB.Id}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.PatchAsync(
                    $"/api/FeeStructure/{fixture.Data.FeeStructureB.Id}/deactivate", null)).StatusCode);
        }

        await using var verify = fixture.CreateDbContext();
        var allowed = expected == HttpStatusCode.OK;
        Assert.Equal(allowed, await verify.FeeStructures.AnyAsync(item => item.Name == "Parity Fees"));
        var stored = await verify.FeeStructures.SingleAsync(item => item.Id == structure.Id);
        Assert.Equal(allowed ? "Parity Updated" : structure.Name, stored.Name);
        Assert.Equal(allowed ? 701m : structure.HostelFee, stored.HostelFee);
        Assert.Equal(!allowed, stored.IsActive);
        var foreign = await verify.FeeStructures.IgnoreQueryFilters()
            .SingleAsync(item => item.Id == fixture.Data.FeeStructureB.Id);
        Assert.True(foreign.IsActive);
        Assert.Equal(fixture.Data.FeeStructureB.Name, foreign.Name);
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Rbac_administration_api_requires_manage_roles_permission(
        string username, HttpStatusCode expected)
    {
        await fixture.ResetAndSeedAsync();
        var caller = fixture.Data.Users[username];
        var wardenRoleId = fixture.Data.Users["warden-a"].RoleId;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(caller);

        await AssertStatusAsync(client, HttpMethod.Get, "/api/rbac/permissions", expected);
        await AssertStatusAsync(client, HttpMethod.Get, "/api/rbac/roles", expected);
        await AssertStatusAsync(client, HttpMethod.Get, $"/api/rbac/roles/{wardenRoleId}/permissions", expected);
        await AssertStatusAsync(client, HttpMethod.Get,
            $"/api/rbac/users/{fixture.Data.Users["student-a"].UserId}/permissions", expected);
        Assert.Equal(expected, (await client.PostAsJsonAsync("/api/rbac/roles",
            new CreateRoleRequest { RoleCode = "PARITY_ROLE", RoleName = "Parity" })).StatusCode);

        // Self-inspection is open to every authenticated role.
        await AssertStatusAsync(client, HttpMethod.Get, "/api/rbac/me/permissions", HttpStatusCode.OK);

        await using var verify = fixture.CreateDbContext();
        Assert.Equal(expected == HttpStatusCode.OK,
            await verify.SystemRoles.AnyAsync(item => item.RoleCode == "PARITY_ROLE"));
    }

    [Fact]
    public async Task Admin_cannot_create_reserved_roles_edit_system_roles_or_assign_super_admin()
    {
        await fixture.ResetAndSeedAsync();
        var superRoleId = fixture.Data.Users["superadmin-a"].RoleId;
        var adminRoleId = fixture.Data.Users["admin-a"].RoleId;
        var target = fixture.Data.Users["warden-a"];
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        foreach (var reserved in new[] { "SUPER_ADMIN", "ADMIN", "WARDEN", "ACCOUNTANT", "STUDENT" })
        {
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/rbac/roles",
                new CreateRoleRequest { RoleCode = reserved, RoleName = reserved })).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(
            $"/api/rbac/roles/{superRoleId}", new { RoleName = "Renamed" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(
            $"/api/rbac/roles/{adminRoleId}", new { RoleName = "Renamed" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsync(
            $"/api/rbac/roles/{superRoleId}/permissions/{PermissionCodes.ManageRoles}", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = target.UserId, RoleId = superRoleId })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = target.UserId, RoleId = adminRoleId })).StatusCode);

        await using var verify = fixture.CreateDbContext();
        Assert.Equal(target.RoleId,
            (await verify.Users.SingleAsync(item => item.UserId == target.UserId)).RoleId);
        Assert.Equal(5, await verify.SystemRoles.CountAsync());
        Assert.Equal("Platform Owner",
            (await verify.SystemRoles.SingleAsync(item => item.RoleId == superRoleId)).RoleName);
        Assert.Equal("Hostel Owner",
            (await verify.SystemRoles.SingleAsync(item => item.RoleId == adminRoleId)).RoleName);
    }

    [Fact]
    public async Task Cloning_super_admin_role_copies_grants_but_not_role_name_gates()
    {
        await fixture.ResetAndSeedAsync();
        var superRoleId = fixture.Data.Users["superadmin-a"].RoleId;
        var target = fixture.Data.Users["warden-a"];
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var clone = await admin.PostAsJsonAsync($"/api/rbac/roles/{superRoleId}/clone",
            new CreateRoleRequest { RoleCode = "CLONED_PLATFORM", RoleName = "Cloned Platform" });
        Assert.Equal(HttpStatusCode.OK, clone.StatusCode);
        var role = await clone.Content.ReadFromJsonAsync<SystemRole>();
        Assert.NotNull(role);
        Assert.Equal(fixture.Data.TenantA.TenantId, role.TenantId);
        Assert.False(role.IsSystemRole);

        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = target.UserId, RoleId = role.RoleId })).StatusCode);

        using var cloned = await factory.CreateAuthenticatedClientAsync(await LoadUserAsync(target.UserId));
        // Permission policies follow the copied grants...
        await AssertStatusAsync(cloned, HttpMethod.Get, "/api/rbac/roles", HttpStatusCode.OK);
        await AssertStatusAsync(cloned, HttpMethod.Get, "/api/Report/fees", HttpStatusCode.OK);
        // ...but SUPER_ADMIN role-name gates are not inherited by a tenant clone.
        foreach (var path in SuperAdminOnlyReads)
        {
            await AssertStatusAsync(cloned, HttpMethod.Get, path, HttpStatusCode.Forbidden);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await cloned.PostAsJsonAsync("/api/rbac/permissions",
            new CreatePermissionRequest { Code = "parity.clone", Description = "Clone" })).StatusCode);
        // Nor does it keep the WARDEN role-name gates it previously had.
        await AssertStatusAsync(cloned, HttpMethod.Get, "/api/Complaint", HttpStatusCode.Forbidden);
        // And it still cannot hand out the shared SUPER_ADMIN role.
        Assert.Equal(HttpStatusCode.Forbidden, (await cloned.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = fixture.Data.Users["student-a"].UserId, RoleId = superRoleId })).StatusCode);
    }

    [Fact]
    public async Task Delegation_is_bounded_by_granted_permissions_and_custom_roles_lose_role_gates()
    {
        await fixture.ResetAndSeedAsync();
        var target = fixture.Data.Users["accountant-a"];
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var created = await admin.PostAsJsonAsync("/api/rbac/roles",
            new CreateRoleRequest { RoleCode = "REPORT_VIEWER", RoleName = "Report Viewer" });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var role = await created.Content.ReadFromJsonAsync<SystemRole>();
        Assert.NotNull(role);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{PermissionCodes.ReadFinancialReports}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = target.UserId, RoleId = role.RoleId })).StatusCode);

        using var viewer = await factory.CreateAuthenticatedClientAsync(await LoadUserAsync(target.UserId));
        foreach (var path in FinancialReportReads)
        {
            await AssertStatusAsync(viewer, HttpMethod.Get, path, HttpStatusCode.OK);
        }
        await AssertStatusAsync(viewer, HttpMethod.Get, "/api/rbac/roles", HttpStatusCode.Forbidden);
        await AssertStatusAsync(viewer, HttpMethod.Get, "/api/FeeStructure", HttpStatusCode.Forbidden);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync(
            $"/api/students/{fixture.Data.StudentA.StudentId}/balance-transfers/preview")).StatusCode);

        // The viewer cannot grant itself more, and ADMIN cannot grant what it lacks.
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PutAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/{PermissionCodes.ManageRoles}", null)).StatusCode);
        await using (var setup = fixture.CreateDbContext())
        {
            setup.PermissionDefinitions.Add(new PermissionDefinition
            {
                Code = "parity.unheld", Description = "Not held by ADMIN", CreatedAt = DateTime.UtcNow
            });
            await setup.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PutAsync(
            $"/api/rbac/roles/{role.RoleId}/permissions/parity.unheld", null)).StatusCode);

        await using var verify = fixture.CreateDbContext();
        var grants = await verify.RolePermissionGrants
            .Where(item => item.RoleId == role.RoleId)
            .Select(item => item.PermissionCode)
            .ToListAsync();
        Assert.Equal(new[] { PermissionCodes.ReadFinancialReports }, grants);
    }

    [Fact]
    public async Task Deactivated_user_token_is_rejected_by_permission_and_role_gates()
    {
        await fixture.ResetAndSeedAsync();
        var admin = fixture.Data.Users["admin-a"];
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(admin);
        await AssertStatusAsync(client, HttpMethod.Get, "/api/Dashboard/summary", HttpStatusCode.OK);

        // Direct write to the disposable test database; bypasses the last-admin rule on purpose.
        await using (var setup = fixture.CreateDbContext())
        {
            var stored = await setup.Users.SingleAsync(item => item.UserId == admin.UserId);
            stored.IsActive = false;
            await setup.SaveChangesAsync();
        }

        // Current behaviour: UserSessionValidationMiddleware treats a session of an inactive
        // user as inactive and returns 401 before any role or permission gate runs.
        await AssertStatusAsync(client, HttpMethod.Get, "/api/Dashboard/summary", HttpStatusCode.Unauthorized);
        await AssertStatusAsync(client, HttpMethod.Get, "/api/staff", HttpStatusCode.Unauthorized);
        await AssertStatusAsync(client, HttpMethod.Get, "/api/rbac/me/permissions", HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Tenant_b_super_admin_is_isolated_from_tenant_a_data_except_platform_endpoints()
    {
        await fixture.ResetAndSeedAsync();
        var tenantA = fixture.Data.TenantA.TenantId;
        var tenantB = fixture.Data.TenantB.TenantId;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var adminA = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        using var superB = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-b"]);

        var created = await adminA.PostAsJsonAsync("/api/rbac/roles",
            new CreateRoleRequest { RoleCode = "TENANT_A_ONLY", RoleName = "Tenant A Only" });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var roleA = await created.Content.ReadFromJsonAsync<SystemRole>();
        Assert.NotNull(roleA);

        var current = await superB.GetFromJsonAsync<TenantSubscriptionResponse>("/api/subscriptions/current");
        Assert.NotNull(current);
        Assert.Equal(tenantB, current.TenantId);

        var roles = await superB.GetFromJsonAsync<List<SystemRole>>("/api/rbac/roles");
        Assert.NotNull(roles);
        Assert.DoesNotContain(roles, item => item.RoleId == roleA.RoleId);
        Assert.All(roles, item => Assert.True(item.TenantId is null || item.TenantId == tenantB));
        await AssertStatusAsync(superB, HttpMethod.Get,
            $"/api/rbac/roles/{roleA.RoleId}/permissions", HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.NotFound, (await superB.PutAsync(
            $"/api/rbac/roles/{roleA.RoleId}/permissions/{PermissionCodes.ReadFinancialReports}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await superB.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = fixture.Data.Users["warden-a"].UserId, RoleId = fixture.Data.Users["admin-a"].RoleId })).StatusCode);
        await AssertStatusAsync(superB, HttpMethod.Get,
            $"/api/User/{fixture.Data.Users["admin-a"].UserId}", HttpStatusCode.NotFound);
        await AssertStatusAsync(superB, HttpMethod.Get,
            $"/api/rbac/users/{fixture.Data.Users["admin-a"].UserId}/permissions", HttpStatusCode.NotFound);
        var users = await superB.GetStringAsync("/api/User");
        Assert.DoesNotContain("admin-a", users);

        // Current behaviour: SUPER_ADMIN subscription endpoints take an explicit tenant id
        // and are platform-wide, so a tenant-B SUPER_ADMIN can read tenant A's subscription.
        var platformRead = await superB.GetFromJsonAsync<TenantSubscriptionResponse>(
            $"/api/subscriptions/tenants/{tenantA}");
        Assert.NotNull(platformRead);
        Assert.Equal(tenantA, platformRead.TenantId);

        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.RolePermissionGrants.AnyAsync(item => item.RoleId == roleA.RoleId));
        Assert.Equal(fixture.Data.Users["warden-a"].RoleId, (await verify.Users
            .SingleAsync(item => item.UserId == fixture.Data.Users["warden-a"].UserId)).RoleId);
    }

    [Fact]
    public async Task Parity_routes_require_authentication()
    {
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();
        var routes = SuperAdminOnlyReads
            .Concat(FinancialReportReads)
            .Concat(TenantOwnerReads)
            .Select(path => (HttpMethod.Get, path))
            .Concat(new (HttpMethod, string)[]
            {
                (HttpMethod.Get, "/api/subscriptions/tenants/1"),
                (HttpMethod.Post, "/api/Tenant"),
                (HttpMethod.Post, "/api/subscriptions/plans"),
                (HttpMethod.Post, "/api/subscriptions/tenants/1/suspend"),
                (HttpMethod.Post, "/api/FeeStructure"),
                (HttpMethod.Get, "/api/FeeStructure/1"),
                (HttpMethod.Put, "/api/FeeStructure/1"),
                (HttpMethod.Patch, "/api/FeeStructure/1/deactivate"),
                (HttpMethod.Get, "/api/rbac/permissions"),
                (HttpMethod.Post, "/api/rbac/permissions"),
                (HttpMethod.Get, "/api/rbac/roles"),
                (HttpMethod.Post, "/api/rbac/roles"),
                (HttpMethod.Post, "/api/rbac/roles/1/clone"),
                (HttpMethod.Put, "/api/rbac/roles/1"),
                (HttpMethod.Get, "/api/rbac/roles/1/permissions"),
                (HttpMethod.Put, "/api/rbac/roles/1/permissions/x"),
                (HttpMethod.Delete, "/api/rbac/roles/1/permissions/x"),
                (HttpMethod.Get, "/api/rbac/me/permissions"),
                (HttpMethod.Get, "/api/rbac/users/1/permissions")
            });

        foreach (var (method, path) in routes)
        {
            using var request = new HttpRequestMessage(method, path);
            if (method == HttpMethod.Post || method == HttpMethod.Put)
            {
                request.Content = JsonContent.Create(new { });
            }
            using var response = await client.SendAsync(request);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized,
                $"{method} {path} returned {response.StatusCode}.");
        }
    }

    private async Task<User> LoadUserAsync(long userId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Users.AsNoTracking().Include(item => item.Role)
            .SingleAsync(item => item.UserId == userId);
    }

    private static async Task AssertStatusAsync(
        HttpClient client, HttpMethod method, string path, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(method, path);
        using var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == expected,
            $"{method} {path}: expected {expected}, got {response.StatusCode}.");
    }
}
