using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.Rbac;
using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// SUPER_ADMIN is platform-only and does not hold student.view. These tests pin the narrow exception that lets it
/// still bootstrap the first ADMIN and assign shared built-in customer roles, and everything the exception leaves
/// enforced (custom roles, other permissions, tenant boundaries, audit).
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class PlatformRoleAssignmentTests(PostgresFixture fixture)
{
    private const string Code = "student.view";

    private static object NewUser(long tenantId, string username, long roleId) => new
    {
        TenantId = tenantId, Username = username, Password = TestDataSeeder.Password,
        FullName = "Platform Test", RoleId = roleId
    };

    private async Task<long> SharedRoleIdAsync(string roleCode)
    {
        await using var context = fixture.CreateDbContext();
        return (await context.SystemRoles.IgnoreQueryFilters()
            .SingleAsync(item => item.RoleCode == roleCode && item.TenantId == null && item.IsSystemRole)).RoleId;
    }

    private async Task<int> AuditCountAsync(long tenantId, string action, long? entityId = null)
    {
        await using var context = fixture.CreateDbContextForTenant(tenantId);
        return await context.AuditLogs.CountAsync(item => item.TenantId == tenantId && item.ActionName == action &&
            (entityId == null || item.EntityId == entityId));
    }

    private async Task<long> UserRoleAsync(long userId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Users.IgnoreQueryFilters().Where(item => item.UserId == userId)
            .Select(item => item.RoleId).SingleAsync();
    }

    private async Task GrantAsync(long roleId, long tenantId, string code)
    {
        await using var context = fixture.CreateDbContext();
        context.RolePermissionGrants.Add(new RolePermissionGrant { RoleId = roleId, TenantId = tenantId, PermissionCode = code });
        await context.SaveChangesAsync();
    }

    private static async Task<List<string>> MyCodesAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<EffectivePermissionDto>>("/api/rbac/me/permissions"))!
            .Select(item => item.Code).ToList();

    [Fact]
    public async Task First_admin_bootstrap_works_without_student_view_and_is_audited()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var super = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);
        var adminRole = fixture.Data.Users["admin-a"].RoleId;
        var tenantB = fixture.Data.TenantB.TenantId;
        Assert.DoesNotContain(Code, await MyCodesAsync(super));

        using var response = await super.PostAsJsonAsync("/api/User", NewUser(tenantB, "first-admin-b", adminRole));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var verify = fixture.CreateDbContextForTenant(tenantB);
        var created = await verify.Users.SingleAsync(item => item.TenantId == tenantB && item.Username == "first-admin-b");
        Assert.Equal(adminRole, created.RoleId);
        Assert.Equal(1, await AuditCountAsync(tenantB, "CreateUserRole", created.UserId));
        // The exception never gave SUPER_ADMIN the customer-data permission.
        Assert.DoesNotContain(Code, await MyCodesAsync(super));
    }

    [Theory]
    [InlineData("ADMIN")]
    [InlineData("WARDEN")]
    [InlineData("ACCOUNTANT")]
    [InlineData("STUDENT")]
    public async Task Super_admin_assigns_each_shared_built_in_customer_role_and_it_is_audited(string roleCode)
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var super = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);
        var target = fixture.Data.Users["warden-a"];
        var roleId = await SharedRoleIdAsync(roleCode);
        var tenantA = fixture.Data.TenantA.TenantId;

        using var response = await super.PutAsJsonAsync("/api/User/assign-role", new { target.UserId, RoleId = roleId });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(roleId, await UserRoleAsync(target.UserId));
        var expectedAudits = roleCode == "WARDEN" ? 0 : 1; // assigning the role the user already holds is a no-op
        Assert.Equal(expectedAudits, await AuditCountAsync(tenantA, "AssignRole", target.UserId));
        Assert.DoesNotContain(Code, await MyCodesAsync(super));
    }

    [Fact]
    public async Task Cross_tenant_and_actor_boundaries_stay_enforced()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var super = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var adminRole = fixture.Data.Users["admin-a"].RoleId;
        var wardenRole = fixture.Data.Users["warden-a"].RoleId;
        var tenantA = fixture.Data.TenantA.TenantId;
        var tenantB = fixture.Data.TenantB.TenantId;

        // A tenant ADMIN can neither bootstrap another tenant nor assign a shared role at all (SUPER_ADMIN only).
        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.PostAsJsonAsync("/api/User", NewUser(tenantB, "by-admin", adminRole))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { fixture.Data.Users["student-a"].UserId, RoleId = fixture.Data.Users["accountant-a"].RoleId })).StatusCode);
        // Cross-tenant creation is limited to the first ADMIN: another role is refused.
        Assert.Equal(HttpStatusCode.Conflict,
            (await super.PostAsJsonAsync("/api/User", NewUser(tenantB, "wrong-role", wardenRole))).StatusCode);
        // A user of another tenant is invisible to this SUPER_ADMIN.
        Assert.Equal(HttpStatusCode.NotFound, (await super.PutAsJsonAsync("/api/User/assign-role",
            new { fixture.Data.Users["superadmin-b"].UserId, RoleId = wardenRole })).StatusCode);
        Assert.Equal(0, await AuditCountAsync(tenantB, "CreateUserRole"));
        Assert.Equal(0, await AuditCountAsync(tenantA, "AssignRole"));

        // The first ADMIN succeeds; a second cross-tenant ADMIN is then refused and leaves no audit row.
        Assert.Equal(HttpStatusCode.OK,
            (await super.PostAsJsonAsync("/api/User", NewUser(tenantB, "first-admin", adminRole))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await super.PostAsJsonAsync("/api/User", NewUser(tenantB, "second-admin", adminRole))).StatusCode);
        Assert.Equal(1, await AuditCountAsync(tenantB, "CreateUserRole"));
    }

    [Fact]
    public async Task Last_admin_protection_still_applies_to_super_admin_role_changes()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var super = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);
        var admin = fixture.Data.Users["admin-a"];

        Assert.Equal(HttpStatusCode.Conflict, (await super.PutAsJsonAsync("/api/User/assign-role",
            new { admin.UserId, RoleId = fixture.Data.Users["student-a"].RoleId })).StatusCode);
        Assert.Equal(admin.RoleId, await UserRoleAsync(admin.UserId));
        Assert.Equal(0, await AuditCountAsync(fixture.Data.TenantA.TenantId, "AssignRole", admin.UserId));
    }

    [Fact]
    public async Task Custom_roles_and_other_permissions_still_need_full_authority()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var super = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);
        var tenantA = fixture.Data.TenantA.TenantId;
        var target = fixture.Data.Users["warden-a"];
        var before = target.RoleId;
        SystemRole custom;
        await using (var setup = fixture.CreateDbContext())
        {
            custom = new SystemRole { TenantId = tenantA, RoleCode = "CUSTOM_AUTH", RoleName = "Custom", CreatedAt = DateTime.UtcNow };
            setup.SystemRoles.Add(custom);
            await setup.SaveChangesAsync();
        }

        // A custom role holding even the excluded permission (a stray grant) gets no exception.
        await GrantAsync(custom.RoleId, tenantA, Code);
        Assert.Equal(HttpStatusCode.Forbidden, (await super.PutAsJsonAsync("/api/User/assign-role",
            new { target.UserId, RoleId = custom.RoleId })).StatusCode);
        // A custom role with some other permission SUPER_ADMIN lacks is refused as well.
        await using (var setup = fixture.CreateDbContext())
        {
            await setup.RolePermissionGrants.IgnoreQueryFilters().Where(item => item.RoleId == custom.RoleId).ExecuteDeleteAsync();
        }
        await GrantAsync(custom.RoleId, tenantA, "extra.permission");
        Assert.Equal(HttpStatusCode.Forbidden, (await super.PutAsJsonAsync("/api/User/assign-role",
            new { target.UserId, RoleId = custom.RoleId })).StatusCode);

        // The exception covers only the excluded customer-data permission of a shared role: any other extra grant on
        // a shared built-in role is still checked.
        var accountantRole = fixture.Data.Users["accountant-a"].RoleId;
        await GrantAsync(accountantRole, tenantA, "extra.permission");
        Assert.Equal(HttpStatusCode.Forbidden, (await super.PutAsJsonAsync("/api/User/assign-role",
            new { target.UserId, RoleId = accountantRole })).StatusCode);

        Assert.Equal(before, await UserRoleAsync(target.UserId));
        Assert.Equal(0, await AuditCountAsync(tenantA, "AssignRole", target.UserId));
    }

    [Fact]
    public async Task Super_admin_never_holds_student_view_and_cannot_be_granted_it()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        var superUser = fixture.Data.Users["superadmin-a"];
        using var super = await factory.CreateAuthenticatedClientAsync(superUser);

        Assert.Equal(HttpStatusCode.Forbidden, (await super.GetAsync("/api/Student/list")).StatusCode);
        Assert.DoesNotContain(Code, await MyCodesAsync(super));
        await using (var context = fixture.CreateDbContext())
        {
            Assert.False(await context.RolePermissionGrants.IgnoreQueryFilters()
                .AnyAsync(item => item.RoleId == superUser.RoleId && item.PermissionCode == Code));
        }
        // Granting it to the shared SUPER_ADMIN role through the API is refused, and a custom role cannot take it.
        Assert.Equal(HttpStatusCode.Conflict,
            (await super.PutAsync($"/api/rbac/roles/{superUser.RoleId}/permissions/{Code}", null)).StatusCode);
        // The role-gated legacy read is deliberately unchanged.
        Assert.Equal(HttpStatusCode.OK, (await super.GetAsync("/api/Student")).StatusCode);
    }
}
