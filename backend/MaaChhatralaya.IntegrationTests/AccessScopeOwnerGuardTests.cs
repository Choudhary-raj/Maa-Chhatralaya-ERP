using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.AccessScopes;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Tests the service's own owner guard directly, below the HTTP gate. The controller attribute and session
/// validation already stop most callers, so these cases cannot be reached over HTTP: the caller's claims are
/// built to match the database exactly (active, same role id), leaving only the role definition and the
/// active flag for the service to judge.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class AccessScopeOwnerGuardTests(PostgresFixture fixture)
{
    [Theory]
    [InlineData("WARDEN", false)]
    [InlineData("ACCOUNTANT", false)]
    [InlineData("STUDENT", false)]
    [InlineData("ADMIN", true)]
    [InlineData("SUPER_ADMIN", true)]
    public async Task A_tenant_custom_role_named_like_an_owner_role_or_a_non_owner_role_is_refused_everywhere(
        string roleCode, bool tenantCustomRole)
    {
        await using var app = await StartAsync();
        // Identical code, but tenant-owned and not a system role: it must not count as the built-in owner.
        var actor = await AddUserAsync(fixture.Data.TenantA.TenantId, "guard-actor", roleCode, tenantCustomRole);

        await AssertRefusedEverywhereAsync(app, actor);
    }

    [Theory]
    [InlineData("ADMIN")]
    [InlineData("SUPER_ADMIN")]
    public async Task A_global_role_with_an_owner_code_that_is_not_a_system_role_is_refused_everywhere(string roleCode)
    {
        await using var app = await StartAsync();
        // Only privileged SQL can create this: a shared role (no tenant) that carries an owner code without
        // being one of the built-in system roles. The database does not forbid it, so the guard must.
        await using (var context = fixture.CreateDbContext())
        {
            context.SystemRoles.Add(new SystemRole
            {
                TenantId = null, RoleCode = roleCode, RoleName = roleCode, IsSystemRole = false,
                CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        await using var lookup = fixture.CreateDbContext();
        var role = await lookup.SystemRoles.IgnoreQueryFilters()
            .SingleAsync(item => item.TenantId == null && item.RoleCode == roleCode && !item.IsSystemRole);
        var actor = new User
        {
            TenantId = fixture.Data.TenantA.TenantId, Username = "global-impostor", FullName = "x",
            PasswordHash = "x", RoleId = role.RoleId, IsActive = true, CreatedAt = DateTime.UtcNow
        };
        lookup.Users.Add(actor);
        await lookup.SaveChangesAsync();

        await AssertRefusedEverywhereAsync(app, actor);
    }
    [Fact]
    public async Task An_inactive_actor_with_an_owner_role_and_matching_role_id_is_refused_everywhere()
    {
        await using var app = await StartAsync();
        var actor = await AddUserAsync(fixture.Data.TenantA.TenantId, "inactive-owner", "ADMIN", customRole: false);
        await SetInactiveAsync(actor.UserId);

        await AssertRefusedEverywhereAsync(app, actor);
    }

    [Fact]
    public async Task A_missing_actor_is_refused()
    {
        await using var app = await StartAsync();
        var ghost = new User { UserId = long.MaxValue, TenantId = fixture.Data.TenantA.TenantId, RoleId = 1 };

        await AssertRefusedEverywhereAsync(app, ghost);
    }

    [Theory]
    [InlineData("admin-a")]
    [InlineData("superadmin-a")]
    public async Task A_valid_built_in_owner_passes_the_guard_and_is_the_recorded_granter(string owner)
    {
        await using var app = await StartAsync();
        var actor = fixture.Data.Users[owner];
        var warden = fixture.Data.Users["warden-a"];

        var created = await app.Run(actor, service => service.AssignAsync(Request(warden, app.HostelA)));

        Assert.Equal(actor.UserId, created.GrantedByUserId);
        Assert.Single(await RowsAsync());
        Assert.Single(await AuditsAsync(), item => item.ActionName == "AssignAccessScope");
        Assert.Single(await app.Run(actor, service => service.ListAsync(null, includeRevoked: false)));
        Assert.False((await app.Run(actor, service => service.GetReadinessAsync())).ScopesEnforced);
        var revoked = await app.Run(actor, service => service.RevokeAsync(created.AccessScopeId));
        Assert.Equal(actor.UserId, revoked.RevokedByUserId);
        Assert.Single(await AuditsAsync(), item => item.ActionName == "RevokeAccessScope");
    }

    [Fact]
    public async Task A_valid_owner_of_another_tenant_cannot_reach_tenant_a_users_hostels_or_scopes()
    {
        await using var app = await StartAsync();
        var ownerA = fixture.Data.Users["admin-a"];
        var ownerB = fixture.Data.Users["superadmin-b"];
        var warden = fixture.Data.Users["warden-a"];
        var created = await app.Run(ownerA, service => service.AssignAsync(Request(warden, app.HostelA)));
        var before = await StateAsync();

        await Assert.ThrowsAsync<NotFoundException>(
            () => app.Run(ownerB, service => service.AssignAsync(Request(warden, app.HostelA))));
        await Assert.ThrowsAsync<NotFoundException>(
            () => app.Run(ownerB, service => service.RevokeAsync(created.AccessScopeId)));
        Assert.Empty(await app.Run(ownerB, service => service.ListAsync(null, includeRevoked: true)));
        Assert.Equal(before, await StateAsync());
    }

    private async Task AssertRefusedEverywhereAsync(App app, User actor)
    {
        var warden = fixture.Data.Users["warden-a"];
        // A real scope owned by tenant A exists, so a refused revoke could be seen to change it.
        var existing = await app.Run(fixture.Data.Users["admin-a"],
            service => service.AssignAsync(Request(warden, app.HostelA)));
        var before = await StateAsync();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => app.Run(actor, service => service.AssignAsync(Request(warden, null, app.BranchA))));
        await Assert.ThrowsAsync<ForbiddenException>(
            () => app.Run(actor, service => service.RevokeAsync(existing.AccessScopeId)));
        await Assert.ThrowsAsync<ForbiddenException>(
            () => app.Run(actor, service => service.ListAsync(null, includeRevoked: true)));
        await Assert.ThrowsAsync<ForbiddenException>(
            () => app.Run(actor, service => service.GetReadinessAsync()));

        Assert.Equal(before, await StateAsync());
    }

    private static AssignAccessScopeRequest Request(User user, long? hostel, long? branch = null) =>
        new() { UserId = user.UserId, RoleId = user.RoleId, HostelId = hostel, BranchId = branch };

    private async Task<App> StartAsync()
    {
        await fixture.ResetAndSeedAsync();
        var data = fixture.Data;
        var hostel = await fixture.LinkBranchToHostelAsync(data.TenantA.TenantId, data.StudentA.BranchId);
        return new App(new ApiFactory(fixture.ConnectionString), hostel, data.StudentA.BranchId);
    }

    private sealed class App(ApiFactory factory, long hostelA, long branchA) : IAsyncDisposable
    {
        public long HostelA => hostelA;
        public long BranchA => branchA;

        // Runs the real service with claims taken from the user's current database row, as a valid token would carry.
        public async Task<T> Run<T>(User actor, Func<IAccessScopeService, Task<T>> action)
        {
            await using var configured = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ICurrentUserService>();
                services.AddScoped<ICurrentUserService>(_ => new Caller(actor));
                services.RemoveAll<ITenantExecutionContext>();
                services.AddScoped<ITenantExecutionContext>(_ => new Tenant(actor.TenantId));
            }));
            await using var scope = configured.Services.CreateAsyncScope();
            return await action(scope.ServiceProvider.GetRequiredService<IAccessScopeService>());
        }

        public ValueTask DisposeAsync()
        {
            factory.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class Caller(User user) : ICurrentUserService
    {
        public long UserId => user.UserId;
        public long TenantId => user.TenantId;
        public long RoleId => user.RoleId;
        public long SessionId => 0;
        public string Username => user.Username ?? string.Empty;
    }

    private sealed class Tenant(long tenantId) : ITenantExecutionContext
    {
        public long TenantId => tenantId;
    }

    private async Task<User> AddUserAsync(long tenantId, string username, string roleCode, bool customRole)
    {
        await using var context = fixture.CreateDbContext();
        var role = customRole
            ? new SystemRole
            {
                TenantId = tenantId, RoleCode = roleCode, RoleName = roleCode, IsSystemRole = false,
                CreatedAt = DateTime.UtcNow
            }
            : await context.SystemRoles.SingleAsync(item => item.TenantId == null && item.RoleCode == roleCode);
        var user = new User
        {
            TenantId = tenantId, Username = username, FullName = username, PasswordHash = "x", Role = role,
            IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    private async Task SetInactiveAsync(long userId)
    {
        await using var context = fixture.CreateDbContext();
        Assert.Equal(1, await context.Users.IgnoreQueryFilters().Where(item => item.UserId == userId)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false)));
    }

    private async Task<List<UserAccessScope>> RowsAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.UserAccessScopes.IgnoreQueryFilters().OrderBy(item => item.UserAccessScopeId).ToListAsync();
    }

    private async Task<List<AuditLog>> AuditsAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.AuditLogs.IgnoreQueryFilters()
            .Where(item => item.ModuleName == "RBAC" && item.EntityName == "UserAccessScope")
            .OrderBy(item => item.AuditLogId).ToListAsync();
    }

    private async Task<string> StateAsync()
    {
        var rows = (await RowsAsync()).Select(item =>
            $"{item.UserAccessScopeId}:{item.UserId}:{item.RoleId}:{item.HostelId}:{item.BranchId}:" +
            $"{item.GrantedByUserId}:{item.RevokedByUserId}:{item.RevokedAtUtc:O}");
        var audits = (await AuditsAsync()).Select(item => $"{item.AuditLogId}:{item.ActionName}");
        return string.Join("|", rows) + "#" + string.Join("|", audits);
    }
}
