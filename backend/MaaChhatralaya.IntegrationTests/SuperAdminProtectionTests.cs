using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Rbac;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Regression tests for the SUPER_ADMIN protection fix: only a system SUPER_ADMIN may
/// reassign, deactivate or modify a SUPER_ADMIN user, and the last active SUPER_ADMIN
/// of a tenant cannot be removed. Failed attempts must leave users, roles and sessions unchanged.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class SuperAdminProtectionTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Admin_cannot_reassign_a_super_admin_and_state_is_unchanged()
    {
        await fixture.ResetAndSeedAsync();
        var super = fixture.Data.Users["superadmin-a"];
        var adminRoleId = fixture.Data.Users["admin-a"].RoleId;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var superClient = await factory.CreateAuthenticatedClientAsync(super);
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var custom = await CreateRoleAsync(admin, "DEMOTION_TARGET");

        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = super.UserId, RoleId = custom.RoleId })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = super.UserId, RoleId = adminRoleId })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.PatchAsync($"/api/User/{super.UserId}/deactivate", null)).StatusCode);

        await AssertUnchangedAsync(super, superClient);
    }

    [Fact]
    public async Task Custom_roles_cloned_from_privileged_roles_cannot_change_a_super_admin()
    {
        await fixture.ResetAndSeedAsync();
        var super = fixture.Data.Users["superadmin-a"];
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var superClient = await factory.CreateAuthenticatedClientAsync(super);
        using var admin = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var platformClone = await CloneRoleAsync(admin, super.RoleId, "CLONED_PLATFORM");
        var ownerClone = await CloneRoleAsync(admin, fixture.Data.Users["admin-a"].RoleId, "CLONED_OWNER");
        var warden = fixture.Data.Users["warden-a"];
        var accountant = fixture.Data.Users["accountant-a"];
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = warden.UserId, RoleId = platformClone.RoleId })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = accountant.UserId, RoleId = ownerClone.RoleId })).StatusCode);

        foreach (var escalated in new[] { warden.UserId, accountant.UserId })
        {
            using var client = await factory.CreateAuthenticatedClientAsync(await LoadUserAsync(escalated));
            var ownRole = (await LoadUserAsync(escalated)).RoleId;
            // The clones hold rbac.roles.manage, so the policy passes; the service must refuse.
            await AssertStatusAsync(client, HttpMethod.Get, "/api/rbac/roles", HttpStatusCode.OK);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync("/api/User/assign-role",
                new { UserId = super.UserId, RoleId = ownRole })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await client.PatchAsync($"/api/User/{super.UserId}/deactivate", null)).StatusCode);
        }

        await AssertUnchangedAsync(super, superClient);
    }

    [Fact]
    public async Task Service_layer_rejects_non_super_admin_deactivate_and_update_of_a_super_admin()
    {
        await fixture.ResetAndSeedAsync();
        var super = fixture.Data.Users["superadmin-a"];
        var admin = fixture.Data.Users["admin-a"];
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var superClient = await factory.CreateAuthenticatedClientAsync(super);
        using var asAdmin = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICurrentUserService>();
            services.AddScoped<ICurrentUserService>(_ => new StubCurrentUser(admin));
        }));

        await using (var scope = asAdmin.Services.CreateAsyncScope())
        {
            var rbac = scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>();
            await Assert.ThrowsAsync<ForbiddenException>(() => rbac.DeactivateUserAsync(super.UserId));
        }
        await using (var scope = asAdmin.Services.CreateAsyncScope())
        {
            var rbac = scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>();
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                rbac.UpdateUserProfileAsync(super.UserId, "Hijacked", "x@example.test", "0"));
        }
        await using (var scope = asAdmin.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<IUserService>();
            var loaded = await users.GetByIdAsync(super.UserId);
            Assert.NotNull(loaded);
            loaded.FullName = "Hijacked";
            await Assert.ThrowsAsync<ForbiddenException>(() => users.UpdateAsync(loaded));
        }

        await AssertUnchangedAsync(super, superClient);
        await using var verify = fixture.CreateDbContext();
        Assert.Equal(super.FullName,
            (await verify.Users.SingleAsync(item => item.UserId == super.UserId)).FullName);
    }

    [Fact]
    public async Task Last_super_admin_of_a_tenant_cannot_be_deactivated_or_reassigned()
    {
        await fixture.ResetAndSeedAsync();
        var super = fixture.Data.Users["superadmin-a"];
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var superClient = await factory.CreateAuthenticatedClientAsync(super);
        var custom = await CreateRoleAsync(superClient, "SELF_DEMOTION");

        Assert.Equal(HttpStatusCode.Conflict,
            (await superClient.PatchAsync($"/api/User/{super.UserId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await superClient.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = super.UserId, RoleId = custom.RoleId })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await superClient.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = super.UserId, RoleId = fixture.Data.Users["admin-a"].RoleId })).StatusCode);

        await AssertUnchangedAsync(super, superClient);
    }

    [Fact]
    public async Task Concurrent_mutual_super_admin_deactivations_leave_one_active_super_admin()
    {
        await fixture.ResetAndSeedAsync();
        var super = fixture.Data.Users["superadmin-a"];
        var second = await AddUserAsync("second-super-a", super.TenantId, super.RoleId);
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var first = await factory.CreateAuthenticatedClientAsync(super);
        using var other = await factory.CreateAuthenticatedClientAsync(second);

        var results = await Task.WhenAll(
            first.PatchAsync($"/api/User/{second.UserId}/deactivate", null),
            other.PatchAsync($"/api/User/{super.UserId}/deactivate", null));

        // The tenant lock serializes the two; the loser is refused and nothing else changes.
        Assert.Single(results, item => item.StatusCode == HttpStatusCode.OK);
        await using var verify = fixture.CreateDbContext();
        Assert.Equal(1, await verify.Users.CountAsync(item =>
            item.TenantId == super.TenantId && item.RoleId == super.RoleId && item.IsActive));
    }

    [Fact]
    public async Task Super_admin_can_update_reassign_and_deactivate_another_super_admin()
    {
        await fixture.ResetAndSeedAsync();
        var super = fixture.Data.Users["superadmin-a"];
        var adminRoleId = fixture.Data.Users["admin-a"].RoleId;
        var second = await AddUserAsync("second-super-a", super.TenantId, super.RoleId);
        var third = await AddUserAsync("third-super-a", super.TenantId, super.RoleId);
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var superClient = await factory.CreateAuthenticatedClientAsync(super);
        using var secondClient = await factory.CreateAuthenticatedClientAsync(second);

        Assert.Equal(HttpStatusCode.OK, (await superClient.PutAsJsonAsync($"/api/User/{second.UserId}", new
        {
            FullName = "Second Renamed", Email = "second@example.test", Phone = "100"
        })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await superClient.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = second.UserId, RoleId = adminRoleId })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await superClient.PatchAsync($"/api/User/{third.UserId}/deactivate", null)).StatusCode);

        // Reassignment revokes the target's sessions, as before.
        await AssertStatusAsync(secondClient, HttpMethod.Get, "/api/rbac/me/permissions", HttpStatusCode.Unauthorized);

        await using var verify = fixture.CreateDbContext();
        var storedSecond = await verify.Users.SingleAsync(item => item.UserId == second.UserId);
        Assert.Equal("Second Renamed", storedSecond.FullName);
        Assert.Equal(adminRoleId, storedSecond.RoleId);
        Assert.False((await verify.Users.SingleAsync(item => item.UserId == third.UserId)).IsActive);
        Assert.Equal(1, await verify.Users.CountAsync(item =>
            item.TenantId == super.TenantId && item.RoleId == super.RoleId && item.IsActive));
    }

    [Fact]
    public async Task Super_admin_protection_is_tenant_isolated()
    {
        await fixture.ResetAndSeedAsync();
        var superA = fixture.Data.Users["superadmin-a"];
        var superB = fixture.Data.Users["superadmin-b"];
        await AddUserAsync("second-super-a", superA.TenantId, superA.RoleId);
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var clientA = await factory.CreateAuthenticatedClientAsync(superA);
        using var clientB = await factory.CreateAuthenticatedClientAsync(superB);

        Assert.Equal(HttpStatusCode.NotFound, (await clientB.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = superA.UserId, RoleId = fixture.Data.Users["admin-a"].RoleId })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientB.PatchAsync($"/api/User/{superA.UserId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clientB.PutAsJsonAsync($"/api/User/{superA.UserId}", new
        {
            FullName = "Foreign", Email = "f@example.test", Phone = "1"
        })).StatusCode);

        // Tenant A has two SUPER_ADMINs, but tenant B's only one is still protected.
        Assert.Equal(HttpStatusCode.Conflict,
            (await clientB.PatchAsync($"/api/User/{superB.UserId}/deactivate", null)).StatusCode);

        await AssertUnchangedAsync(superA, clientA);
        await AssertUnchangedAsync(superB, clientB);
    }

    [Fact]
    public async Task Existing_last_admin_safeguard_is_preserved()
    {
        await fixture.ResetAndSeedAsync();
        var admin = fixture.Data.Users["admin-a"];
        var studentRoleId = fixture.Data.Users["student-a"].RoleId;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var superClient = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);

        Assert.Equal(HttpStatusCode.Conflict, (await superClient.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = admin.UserId, RoleId = studentRoleId })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await superClient.PatchAsync($"/api/User/{admin.UserId}/deactivate", null)).StatusCode);

        await AddUserAsync("second-admin-a", admin.TenantId, admin.RoleId);
        Assert.Equal(HttpStatusCode.OK, (await superClient.PutAsJsonAsync("/api/User/assign-role",
            new { UserId = admin.UserId, RoleId = studentRoleId })).StatusCode);

        await using var verify = fixture.CreateDbContext();
        Assert.Equal(studentRoleId, (await verify.Users.SingleAsync(item => item.UserId == admin.UserId)).RoleId);
    }

    private async Task AssertUnchangedAsync(User expected, HttpClient sessionClient)
    {
        await using var verify = fixture.CreateDbContext();
        var stored = await verify.Users.SingleAsync(item => item.UserId == expected.UserId);
        Assert.Equal(expected.RoleId, stored.RoleId);
        Assert.True(stored.IsActive);
        Assert.False(await verify.UserSessions.AnyAsync(item =>
            item.UserId == expected.UserId && item.RevokedAtUtc != null));
        Assert.False(await verify.RefreshTokens.AnyAsync(item =>
            item.UserId == expected.UserId && item.RevokedAtUtc != null));
        Assert.False(await verify.AuditLogs.AnyAsync(item => item.ModuleName == "RBAC" &&
            (item.ActionName == "AssignRole" || item.ActionName == "DeactivateUser") &&
            item.EntityId == expected.UserId));
        await AssertStatusAsync(sessionClient, HttpMethod.Get, "/api/rbac/me/permissions", HttpStatusCode.OK);
    }

    private async Task<User> AddUserAsync(string username, long tenantId, long roleId)
    {
        long userId;
        await using (var setup = fixture.CreateDbContext())
        {
            var user = new User
            {
                TenantId = tenantId, RoleId = roleId, Username = username, FullName = username,
                PasswordHash = fixture.Data.Users["superadmin-a"].PasswordHash,
                IsActive = true, CreatedAt = DateTime.UtcNow
            };
            setup.Users.Add(user);
            await setup.SaveChangesAsync();
            userId = user.UserId;
        }
        return await LoadUserAsync(userId);
    }

    private async Task<User> LoadUserAsync(long userId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Users.AsNoTracking().Include(item => item.Role)
            .SingleAsync(item => item.UserId == userId);
    }

    private static async Task<SystemRole> CreateRoleAsync(HttpClient client, string code)
    {
        var response = await client.PostAsJsonAsync("/api/rbac/roles",
            new CreateRoleRequest { RoleCode = code, RoleName = code });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var role = await response.Content.ReadFromJsonAsync<SystemRole>();
        Assert.NotNull(role);
        return role;
    }

    private static async Task<SystemRole> CloneRoleAsync(HttpClient client, long sourceRoleId, string code)
    {
        var response = await client.PostAsJsonAsync($"/api/rbac/roles/{sourceRoleId}/clone",
            new CreateRoleRequest { RoleCode = code, RoleName = code });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var role = await response.Content.ReadFromJsonAsync<SystemRole>();
        Assert.NotNull(role);
        return role;
    }

    private static async Task AssertStatusAsync(
        HttpClient client, HttpMethod method, string path, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(method, path);
        using var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == expected,
            $"{method} {path}: expected {expected}, got {response.StatusCode}.");
    }

    private sealed class StubCurrentUser(User user) : ICurrentUserService
    {
        public long UserId => user.UserId;
        public long TenantId => user.TenantId;
        public long RoleId => user.RoleId;
        public long SessionId => 1;
        public string Username => user.Username;
    }
}
