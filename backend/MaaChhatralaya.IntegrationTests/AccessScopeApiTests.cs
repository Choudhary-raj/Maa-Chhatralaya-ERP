using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// ADMIN and SUPER_ADMIN record which Hostel or Branch a user is mapped to. Scopes are only recorded:
/// no test here, and no endpoint, treats them as granting or restricting anything.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class AccessScopeApiTests(PostgresFixture fixture)
{
    private const string Url = "/api/AccessScopes";

    [Theory]
    [InlineData("admin-a")]
    [InlineData("superadmin-a")]
    public async Task Owner_roles_assign_list_and_revoke_scopes_and_every_change_is_audited(string owner)
    {
        await using var app = await StartAsync();
        using var client = await app.ClientAsync(owner);
        var warden = fixture.Data.Users["warden-a"];
        var accountant = fixture.Data.Users["accountant-a"];
        var actor = fixture.Data.Users[owner];

        var hostelScope = await AssignOkAsync(client, warden, hostel: app.HostelA);
        var branchScope = await AssignOkAsync(client, accountant, branch: app.BranchA);

        Assert.Equal(warden.UserId, hostelScope.GetProperty("userId").GetInt64());
        Assert.Equal(warden.RoleId, hostelScope.GetProperty("roleId").GetInt64());
        Assert.Equal(app.HostelA, hostelScope.GetProperty("hostelId").GetInt64());
        Assert.Equal(JsonValueKind.Null, hostelScope.GetProperty("branchId").ValueKind);
        Assert.Equal(actor.UserId, hostelScope.GetProperty("grantedByUserId").GetInt64());
        Assert.Equal(2, (await ListAsync(client, "")).Count);
        Assert.Single(await ListAsync(client, $"?userId={warden.UserId}"));

        var id = branchScope.GetProperty("accessScopeId").GetInt64();
        using var revoke = await client.PostAsync($"{Url}/{id}/revoke", null);
        Assert.Equal(HttpStatusCode.OK, revoke.StatusCode);

        Assert.Single(await ListAsync(client, ""));
        Assert.Equal(2, (await ListAsync(client, "?includeRevoked=true")).Count);
        var row = Assert.Single(await RowsAsync(), item => item.UserAccessScopeId == id);
        Assert.Equal(actor.UserId, row.RevokedByUserId);
        Assert.NotNull(row.RevokedAtUtc);
        Assert.Equal(app.BranchA, row.BranchId);

        var audits = await AuditsAsync();
        Assert.Equal(2, audits.Count(item => item.ActionName == "AssignAccessScope"));
        var revoked = Assert.Single(audits, item => item.ActionName == "RevokeAccessScope");
        Assert.Equal(id, revoked.EntityId);
        Assert.Equal(actor.UserId, revoked.UserId);
        Assert.Equal(fixture.Data.TenantA.TenantId, revoked.TenantId);
        using var description = JsonDocument.Parse(revoked.Description);
        Assert.Equal(accountant.UserId, description.RootElement.GetProperty("UserId").GetInt64());
        Assert.Equal(app.BranchA, description.RootElement.GetProperty("BranchId").GetInt64());
        Assert.Equal(actor.UserId, description.RootElement.GetProperty("RevokedByUserId").GetInt64());
    }

    [Theory]
    [InlineData("warden-a")]
    [InlineData("accountant-a")]
    [InlineData("student-a")]
    public async Task Other_system_roles_are_forbidden_from_every_endpoint(string username)
    {
        await using var app = await StartAsync();
        var scope = await AssignOkAsync(await app.ClientAsync("admin-a"), fixture.Data.Users["warden-a"], hostel: app.HostelA);
        using var client = await app.ClientAsync(username);

        await AssertForbiddenEverywhereAsync(client, scope.GetProperty("accessScopeId").GetInt64(), app);

        Assert.Single(await RowsAsync());
        Assert.Null((await RowsAsync()).Single().RevokedAtUtc);
    }

    [Fact]
    public async Task A_custom_role_holding_every_permission_is_forbidden_so_delegation_cannot_be_delegated()
    {
        await using var app = await StartAsync();
        var scope = await AssignOkAsync(await app.ClientAsync("admin-a"), fixture.Data.Users["warden-a"], hostel: app.HostelA);
        var caller = await AddCustomRoleUserAsync("DELEGATE", grantEverything: true);
        using var client = await app.ClientForAsync(caller);

        await AssertForbiddenEverywhereAsync(client, scope.GetProperty("accessScopeId").GetInt64(), app);

        Assert.Null((await RowsAsync()).Single().RevokedAtUtc);
    }

    [Fact]
    public async Task An_anonymous_caller_is_refused()
    {
        await using var app = await StartAsync();
        using var anonymous = app.Configured.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Url + "/readiness")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync(Url, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync(Url + "/1/revoke", null)).StatusCode);
        Assert.Empty(await RowsAsync());
    }

    [Fact]
    public async Task Invalid_requests_are_rejected()
    {
        await using var app = await StartAsync();
        using var client = await app.ClientAsync("admin-a");
        var warden = fixture.Data.Users["warden-a"];
        object[] bodies =
        [
            new { UserId = warden.UserId, RoleId = warden.RoleId },
            new { UserId = warden.UserId, RoleId = warden.RoleId, HostelId = app.HostelA, BranchId = app.BranchA },
            new { RoleId = warden.RoleId, HostelId = app.HostelA },
            new { UserId = warden.UserId, HostelId = app.HostelA },
            new { UserId = 0, RoleId = warden.RoleId, HostelId = app.HostelA },
            new { UserId = warden.UserId, RoleId = -1, HostelId = app.HostelA },
            new { UserId = warden.UserId, RoleId = warden.RoleId, HostelId = 0 }
        ];

        foreach (var body in bodies)
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Url, body)).StatusCode);
        }

        Assert.Empty(await RowsAsync());
        Assert.Empty(await AuditsAsync());
    }

    [Fact]
    public async Task Another_tenants_user_hostel_branch_and_scope_are_not_found()
    {
        await using var app = await StartAsync();
        var tenantB = fixture.Data.TenantB.TenantId;
        var hostelB = await fixture.LinkBranchToHostelAsync(tenantB, fixture.Data.StudentB.BranchId);
        var warden = fixture.Data.Users["warden-a"];
        using var adminA = await app.ClientAsync("superadmin-a");
        using var adminB = await app.ClientAsync("superadmin-b");
        var foreignWarden = await AddUserAsync(tenantB, "warden-b", "WARDEN");

        Assert.Equal(HttpStatusCode.NotFound, (await PostScopeAsync(adminA, foreignWarden, hostel: hostelB)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostScopeAsync(adminA, warden, hostel: hostelB)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await PostScopeAsync(adminA, warden, branch: fixture.Data.StudentB.BranchId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostScopeAsync(adminB, warden, hostel: app.HostelA)).StatusCode);
        Assert.Empty(await RowsAsync());

        var scope = await AssignOkAsync(adminA, warden, hostel: app.HostelA);
        var id = scope.GetProperty("accessScopeId").GetInt64();
        Assert.Equal(HttpStatusCode.NotFound, (await adminB.PostAsync($"{Url}/{id}/revoke", null)).StatusCode);
        Assert.Empty(await ListAsync(adminB, "?includeRevoked=true"));
        Assert.Empty(await ListAsync(adminB, $"?userId={warden.UserId}&includeRevoked=true"));
        Assert.Null((await RowsAsync()).Single().RevokedAtUtc);

        var readinessB = await ReadinessAsync(adminB);
        Assert.DoesNotContain(readinessB.GetProperty("usersWithoutScope").EnumerateArray(),
            item => item.GetProperty("userId").GetInt64() == warden.UserId);
        Assert.Empty(readinessB.GetProperty("staleScopes").EnumerateArray());
    }

    [Theory]
    [InlineData("admin-a")]
    [InlineData("superadmin-a")]
    [InlineData("student-a")]
    public async Task Owner_and_student_roles_cannot_be_given_a_scope(string target)
    {
        await using var app = await StartAsync();
        using var client = await app.ClientAsync("superadmin-a");

        Assert.Equal(HttpStatusCode.Conflict,
            (await PostScopeAsync(client, fixture.Data.Users[target], hostel: app.HostelA)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await PostScopeAsync(client, fixture.Data.Users[target], branch: app.BranchA)).StatusCode);

        Assert.Empty(await RowsAsync());
        Assert.Empty(await AuditsAsync());
    }

    [Fact]
    public async Task A_scope_must_name_the_users_current_primary_role()
    {
        await using var app = await StartAsync();
        using var client = await app.ClientAsync("admin-a");
        var warden = fixture.Data.Users["warden-a"];

        foreach (var otherRole in new[]
        {
            fixture.Data.Users["accountant-a"].RoleId, fixture.Data.Users["admin-a"].RoleId, long.MaxValue
        })
        {
            Assert.Equal(HttpStatusCode.Conflict,
                (await PostScopeAsync(client, warden, hostel: app.HostelA, roleId: otherRole)).StatusCode);
        }

        Assert.Empty(await RowsAsync());
    }

    [Fact]
    public async Task Inactive_or_missing_users_hostels_and_branches_are_refused()
    {
        await using var app = await StartAsync();
        using var client = await app.ClientAsync("admin-a");
        var warden = fixture.Data.Users["warden-a"];
        var accountant = fixture.Data.Users["accountant-a"];

        Assert.Equal(HttpStatusCode.NotFound,
            (await PostScopeAsync(client, warden, hostel: long.MaxValue)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await PostScopeAsync(client, warden, branch: long.MaxValue)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(Url,
            new { UserId = long.MaxValue, RoleId = warden.RoleId, HostelId = app.HostelA })).StatusCode);

        await SetActiveAsync("users", "UserId", accountant.UserId, false);
        Assert.Equal(HttpStatusCode.Conflict, (await PostScopeAsync(client, accountant, hostel: app.HostelA)).StatusCode);
        await SetActiveAsync("\"Hostels\"", "HostelId", app.HostelA, false);
        Assert.Equal(HttpStatusCode.Conflict, (await PostScopeAsync(client, warden, hostel: app.HostelA)).StatusCode);
        await SetActiveAsync("branches", "BranchId", app.BranchA, false);
        Assert.Equal(HttpStatusCode.Conflict, (await PostScopeAsync(client, warden, branch: app.BranchA)).StatusCode);

        Assert.Empty(await RowsAsync());
        Assert.Empty(await AuditsAsync());
    }

    [Fact]
    public async Task A_custom_role_of_the_tenant_can_hold_a_scope_and_another_tenants_cannot()
    {
        await using var app = await StartAsync();
        using var client = await app.ClientAsync("admin-a");
        var own = await AddCustomRoleUserAsync("NIGHT_WARDEN", grantEverything: false);
        var foreign = await AddUserAsync(fixture.Data.TenantB.TenantId, "custom-b", "B_ROLE", isCustomRole: true);

        await AssignOkAsync(client, own, branch: app.BranchA);
        Assert.Equal(HttpStatusCode.NotFound, (await PostScopeAsync(client, foreign, branch: app.BranchA)).StatusCode);

        Assert.Single(await RowsAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Duplicate_active_scopes_conflict_but_a_revoked_scope_can_be_granted_again(bool hostelScope)
    {
        await using var app = await StartAsync();
        using var client = await app.ClientAsync("admin-a");
        var warden = fixture.Data.Users["warden-a"];
        long? hostel = hostelScope ? app.HostelA : null;
        long? branch = hostelScope ? null : app.BranchA;

        var first = await AssignOkAsync(client, warden, hostel, branch);
        Assert.Equal(HttpStatusCode.Conflict, (await PostScopeAsync(client, warden, hostel, branch)).StatusCode);
        // A different target is a different scope.
        await AssignOkAsync(client, warden, hostelScope ? null : app.HostelA, hostelScope ? app.BranchA : null);

        using var revoke = await client.PostAsync($"{Url}/{first.GetProperty("accessScopeId").GetInt64()}/revoke", null);
        Assert.Equal(HttpStatusCode.OK, revoke.StatusCode);
        await AssignOkAsync(client, warden, hostel, branch);

        Assert.Equal(3, (await RowsAsync()).Count);
        Assert.Equal(2, (await RowsAsync()).Count(item => item.RevokedAtUtc == null));
        var audits = await AuditsAsync();
        Assert.Equal(3, audits.Count(item => item.ActionName == "AssignAccessScope"));
        Assert.Single(audits, item => item.ActionName == "RevokeAccessScope");
    }

    [Fact]
    public async Task Simultaneous_identical_assignments_apply_exactly_once()
    {
        await using var app = await StartAsync();
        using var client = await app.ClientAsync("admin-a");
        var warden = fixture.Data.Users["warden-a"];

        var statuses = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            using var response = await PostScopeAsync(client, warden, hostel: app.HostelA);
            return response.StatusCode;
        }));

        Assert.Single(statuses, status => status == HttpStatusCode.OK);
        Assert.Equal(7, statuses.Count(status => status == HttpStatusCode.Conflict));
        Assert.Single(await RowsAsync());
        Assert.Single(await AuditsAsync());
    }

    [Fact]
    public async Task Revoking_twice_conflicts_and_simultaneous_revocations_apply_exactly_once()
    {
        await using var app = await StartAsync();
        using var client = await app.ClientAsync("admin-a");
        var id = (await AssignOkAsync(client, fixture.Data.Users["warden-a"], hostel: app.HostelA))
            .GetProperty("accessScopeId").GetInt64();

        var statuses = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            using var response = await client.PostAsync($"{Url}/{id}/revoke", null);
            return response.StatusCode;
        }));

        Assert.Single(statuses, status => status == HttpStatusCode.OK);
        Assert.Equal(7, statuses.Count(status => status == HttpStatusCode.Conflict));
        var revokedAt = (await RowsAsync()).Single().RevokedAtUtc;
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"{Url}/{id}/revoke", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync($"{Url}/{long.MaxValue}/revoke", null)).StatusCode);
        Assert.Equal(revokedAt, (await RowsAsync()).Single().RevokedAtUtc);
        Assert.Single(await AuditsAsync(), item => item.ActionName == "RevokeAccessScope");
    }

    [Fact]
    public async Task A_lagging_clock_still_revokes_never_before_the_grant_and_a_second_revoke_conflicts()
    {
        await using var app = await StartAsync();
        var warden = fixture.Data.Users["warden-a"];
        using var good = await app.ClientAsync("admin-a");
        var id = (await AssignOkAsync(good, warden, hostel: app.HostelA)).GetProperty("accessScopeId").GetInt64();
        var grantedAt = (await RowsAsync()).Single().GrantedAtUtc;

        await using var lagging = app.Configured.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedClock(grantedAt.AddHours(-2)));
        }));
        using var skewed = lagging.CreateClient();
        skewed.DefaultRequestHeaders.Authorization = good.DefaultRequestHeaders.Authorization;

        using var revoke = await skewed.PostAsync($"{Url}/{id}/revoke", null);
        Assert.Equal(HttpStatusCode.OK, revoke.StatusCode);
        var row = (await RowsAsync()).Single();
        Assert.Equal(grantedAt, row.GrantedAtUtc);
        Assert.Equal(grantedAt, row.RevokedAtUtc);
        Assert.Equal(fixture.Data.Users["admin-a"].UserId, row.RevokedByUserId);
        var revokeAudit = Assert.Single(await AuditsAsync(), item => item.ActionName == "RevokeAccessScope");
        Assert.Equal(row.UserAccessScopeId, revokeAudit.EntityId);

        // History is preserved and a second revoke, with either clock, is a conflict that changes nothing.
        Assert.Equal(HttpStatusCode.Conflict, (await skewed.PostAsync($"{Url}/{id}/revoke", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await good.PostAsync($"{Url}/{id}/revoke", null)).StatusCode);
        Assert.Equal(grantedAt, (await RowsAsync()).Single().RevokedAtUtc);
        Assert.Single(await AuditsAsync(), item => item.ActionName == "RevokeAccessScope");
    }

    [Fact]
    public async Task A_lagging_clock_with_a_failing_audit_still_rolls_the_revocation_back()
    {
        await using var app = await StartAsync();
        var warden = fixture.Data.Users["warden-a"];
        using var good = await app.ClientAsync("admin-a");
        var id = (await AssignOkAsync(good, warden, hostel: app.HostelA)).GetProperty("accessScopeId").GetInt64();
        var grantedAt = (await RowsAsync()).Single().GrantedAtUtc;

        await using var failing = app.Configured.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedClock(grantedAt.AddHours(-2)));
            services.RemoveAll<IAuditLogService>();
            services.AddScoped<IAuditLogService, FailingAudit>();
        }));
        using var bad = failing.CreateClient();
        bad.DefaultRequestHeaders.Authorization = good.DefaultRequestHeaders.Authorization;

        Assert.Equal(HttpStatusCode.InternalServerError, (await bad.PostAsync($"{Url}/{id}/revoke", null)).StatusCode);
        var row = (await RowsAsync()).Single();
        Assert.Null(row.RevokedAtUtc);
        Assert.Null(row.RevokedByUserId);
        Assert.Single(await AuditsAsync());
        Assert.Equal(HttpStatusCode.OK, (await good.PostAsync($"{Url}/{id}/revoke", null)).StatusCode);
    }

    [Fact]
    public async Task A_lagging_clock_cannot_revoke_another_tenants_scope()
    {
        await using var app = await StartAsync();
        using var adminA = await app.ClientAsync("admin-a");
        var id = (await AssignOkAsync(adminA, fixture.Data.Users["warden-a"], hostel: app.HostelA))
            .GetProperty("accessScopeId").GetInt64();
        await using var lagging = app.Configured.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedClock(DateTimeOffset.UnixEpoch));
        }));
        using var superB = lagging.CreateClient();
        superB.DefaultRequestHeaders.Authorization = (await app.ClientAsync("superadmin-b")).DefaultRequestHeaders.Authorization;

        Assert.Equal(HttpStatusCode.NotFound, (await superB.PostAsync($"{Url}/{id}/revoke", null)).StatusCode);
        Assert.Null((await RowsAsync()).Single().RevokedAtUtc);
    }

    // Stale tokens: the JWT is issued while the caller is a valid owner, then the database changes
    // underneath it without the session being revoked (older instance, direct SQL). Each case checks every
    // operation is refused and that nothing is written: no scope row change and no audit entry.
    [Theory]
    [InlineData("demoted-to-warden")]
    [InlineData("deactivated")]
    [InlineData("role-swapped-to-super-admin")]
    [InlineData("demoted-then-deactivated")]
    public async Task A_stale_owner_token_is_refused_for_every_operation_and_writes_nothing(string change)
    {
        await using var app = await StartAsync();
        var admin = fixture.Data.Users["admin-a"];
        var warden = fixture.Data.Users["warden-a"];
        using var stale = await app.ClientAsync("admin-a");
        var id = (await AssignOkAsync(stale, warden, hostel: app.HostelA)).GetProperty("accessScopeId").GetInt64();
        // Control: the same token works while the caller is still a valid owner.
        Assert.Equal(HttpStatusCode.OK, (await stale.GetAsync(Url)).StatusCode);

        var wardenRole = fixture.Data.Users["warden-a"].RoleId;
        var superRole = fixture.Data.Users["superadmin-a"].RoleId;
        switch (change)
        {
            case "demoted-to-warden":
                await ExecuteAsync($"UPDATE users SET \"RoleId\" = {wardenRole} WHERE \"UserId\" = {admin.UserId}");
                break;
            case "deactivated":
                await SetActiveAsync("users", "UserId", admin.UserId, false);
                break;
            case "role-swapped-to-super-admin":
                // Still an owner role, but not the role the token was issued for.
                await ExecuteAsync($"UPDATE users SET \"RoleId\" = {superRole} WHERE \"UserId\" = {admin.UserId}");
                break;
            default:
                await ExecuteAsync($"UPDATE users SET \"RoleId\" = {wardenRole} WHERE \"UserId\" = {admin.UserId}");
                await SetActiveAsync("users", "UserId", admin.UserId, false);
                break;
        }

        // A role change is caught by the service recheck (403). A deactivated user is refused even earlier,
        // by session validation (401). Either way every operation is denied.
        var expected = change is "deactivated" or "demoted-then-deactivated"
            ? HttpStatusCode.Unauthorized
            : HttpStatusCode.Forbidden;
        var before = await StateAsync();
        await AssertOwnerOperationsDeniedAsync(stale, id, app, warden, expected);
        Assert.Equal(before, await StateAsync());
    }

    [Fact]
    public async Task A_super_admin_token_demoted_or_deactivated_after_issue_cannot_manage_scopes()
    {
        await using var app = await StartAsync();
        var superAdmin = fixture.Data.Users["superadmin-a"];
        var warden = fixture.Data.Users["warden-a"];
        using var stale = await app.ClientAsync("superadmin-a");
        var id = (await AssignOkAsync(stale, warden, branch: app.BranchA)).GetProperty("accessScopeId").GetInt64();
        var adminRole = fixture.Data.Users["admin-a"].RoleId;

        // Another owner role than the one in the token is refused even though it is still an owner role.
        await ExecuteAsync($"UPDATE users SET \"RoleId\" = {adminRole} WHERE \"UserId\" = {superAdmin.UserId}");
        var before = await StateAsync();
        await AssertOwnerOperationsDeniedAsync(stale, id, app, warden, HttpStatusCode.Forbidden);
        Assert.Equal(before, await StateAsync());

        await SetActiveAsync("users", "UserId", superAdmin.UserId, false);
        await AssertOwnerOperationsDeniedAsync(stale, id, app, warden, HttpStatusCode.Unauthorized);
        Assert.Equal(before, await StateAsync());
    }

    [Fact]
    public async Task Deactivating_the_owner_through_the_api_leaves_the_old_token_unable_to_manage_scopes()
    {
        await using var app = await StartAsync();
        // A second ADMIN, so the existing last-admin protection does not block the deactivation.
        var admin = await AddUserAsync(fixture.Data.TenantA.TenantId, "second-admin", "ADMIN");
        var warden = fixture.Data.Users["warden-a"];
        using var stale = await app.ClientForAsync(admin);
        var id = (await AssignOkAsync(stale, warden, hostel: app.HostelA)).GetProperty("accessScopeId").GetInt64();

        using var superAdmin = await app.ClientAsync("superadmin-a");
        using var deactivate = await superAdmin.PatchAsync($"/api/User/{admin.UserId}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);

        var before = await StateAsync();
        // Session revocation may refuse the token first (401); either way the caller has no authority.
        foreach (var status in await OwnerOperationStatusesAsync(stale, id, app, warden))
        {
            Assert.True(status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden, $"got {(int)status}");
        }

        Assert.Equal(before, await StateAsync());
    }

    [Fact]
    public async Task A_restored_owner_with_a_fresh_token_works_again_after_the_stale_one_was_refused()
    {
        await using var app = await StartAsync();
        var admin = fixture.Data.Users["admin-a"];
        var warden = fixture.Data.Users["warden-a"];
        using var stale = await app.ClientAsync("admin-a");
        await SetActiveAsync("users", "UserId", admin.UserId, false);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostScopeAsync(stale, warden, hostel: app.HostelA)).StatusCode);
        Assert.Empty(await RowsAsync());

        await SetActiveAsync("users", "UserId", admin.UserId, true);
        using var fresh = await app.ClientAsync("admin-a");
        await AssignOkAsync(fresh, warden, hostel: app.HostelA);
        Assert.Single(await RowsAsync());
    }

    [Fact]
    public async Task Another_tenants_owner_is_denied_every_operation_on_tenant_a_data_and_writes_nothing()
    {
        await using var app = await StartAsync();
        var warden = fixture.Data.Users["warden-a"];
        using var adminA = await app.ClientAsync("admin-a");
        var id = (await AssignOkAsync(adminA, warden, hostel: app.HostelA)).GetProperty("accessScopeId").GetInt64();
        using var otherTenant = await app.ClientAsync("superadmin-b");
        var before = await StateAsync();

        // Tenant A's user, Hostel and Branch are all invisible to tenant B's owner.
        Assert.Equal(HttpStatusCode.NotFound, (await PostScopeAsync(otherTenant, warden, hostel: app.HostelA)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostScopeAsync(otherTenant, warden, branch: app.BranchA)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherTenant.PostAsync($"{Url}/{id}/revoke", null)).StatusCode);
        Assert.Empty(await ListAsync(otherTenant, "?includeRevoked=true"));
        Assert.Empty(await ListAsync(otherTenant, $"?userId={warden.UserId}&includeRevoked=true"));
        Assert.Equal(before, await StateAsync());
    }

    // Concurrency. An uncommitted change is held open in a separate transaction while an assignment is
    // sent, so the order is deterministic: the competing change commits first, and the assignment must
    // either wait for it and then see it, or (if it ignores it) finish early, which each test rejects.
    [Theory]
    [InlineData("target-role-changed", HttpStatusCode.Conflict)]
    [InlineData("target-deactivated", HttpStatusCode.Conflict)]
    // Session validation had already passed when the request started, so the service recheck refuses it.
    [InlineData("actor-deactivated", HttpStatusCode.Forbidden)]
    [InlineData("actor-demoted", HttpStatusCode.Forbidden)]
    public async Task An_assignment_waits_for_a_competing_role_change_or_deactivation_and_then_refuses(
        string change, HttpStatusCode expected)
    {
        await using var app = await StartAsync();
        var warden = fixture.Data.Users["warden-a"];
        var admin = fixture.Data.Users["admin-a"];
        using var client = await app.ClientAsync("admin-a");
        await using var held = await HoldTenantLockAsync(fixture.Data.TenantA.TenantId);
        var accountantRole = fixture.Data.Users["accountant-a"].RoleId;
        switch (change)
        {
            case "target-role-changed":
                await held.ExecuteAsync($"UPDATE users SET \"RoleId\" = {accountantRole} WHERE \"UserId\" = {warden.UserId}");
                break;
            case "target-deactivated":
                await held.ExecuteAsync($"UPDATE users SET \"IsActive\" = FALSE WHERE \"UserId\" = {warden.UserId}");
                break;
            case "actor-deactivated":
                await held.ExecuteAsync($"UPDATE users SET \"IsActive\" = FALSE WHERE \"UserId\" = {admin.UserId}");
                break;
            default:
                await held.ExecuteAsync($"UPDATE users SET \"RoleId\" = {accountantRole} WHERE \"UserId\" = {admin.UserId}");
                break;
        }

        var pending = PostScopeAsync(client, warden, hostel: app.HostelA);
        await Task.Delay(1500);
        Assert.False(pending.IsCompleted, "The assignment must wait for the tenant lock held by the competing change.");
        await held.CommitAsync();

        using var response = await pending.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal(expected, response.StatusCode);
        Assert.Empty(await RowsAsync());
        Assert.Empty(await AuditsAsync());
    }

    [Theory]
    [InlineData("hostel")]
    [InlineData("branch")]
    [InlineData("branch-by-hostel-cascade")]
    public async Task An_assignment_never_lands_on_a_hostel_or_branch_deactivated_by_a_competing_change(string target)
    {
        await using var app = await StartAsync();
        var warden = fixture.Data.Users["warden-a"];
        using var client = await app.ClientAsync("admin-a");
        await using var held = await HoldTransactionAsync();
        switch (target)
        {
            case "hostel":
                await held.ExecuteAsync($"UPDATE \"Hostels\" SET \"IsActive\" = FALSE WHERE \"HostelId\" = {app.HostelA}");
                break;
            case "branch":
                await held.ExecuteAsync($"UPDATE branches SET \"IsActive\" = FALSE WHERE \"BranchId\" = {app.BranchA}");
                break;
            default:
                await held.ExecuteAsync($"UPDATE \"Hostels\" SET \"IsActive\" = FALSE WHERE \"HostelId\" = {app.HostelA}");
                await held.ExecuteAsync($"UPDATE branches SET \"IsActive\" = FALSE WHERE \"HostelId\" = {app.HostelA}");
                break;
        }

        var pending = target == "hostel"
            ? PostScopeAsync(client, warden, hostel: app.HostelA)
            : PostScopeAsync(client, warden, branch: app.BranchA);
        await Task.Delay(1500);
        Assert.False(pending.IsCompleted, "The assignment must wait for the competing deactivation to finish.");
        await held.CommitAsync();

        using var response = await pending.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(await RowsAsync());
        Assert.Empty(await AuditsAsync());
    }

    [Fact]
    public async Task Concurrent_assignments_role_changes_and_deactivations_leave_only_valid_scopes_and_matching_audits()
    {
        for (var round = 0; round < 4; round++)
        {
            await using var app = await StartAsync();
            var warden = fixture.Data.Users["warden-a"];
            var accountantRole = fixture.Data.Users["accountant-a"].RoleId;
            using var admin = await app.ClientAsync("admin-a");
            using var superAdmin = await app.ClientAsync("superadmin-a");

            var assigns = Enumerable.Range(0, 6).Select(index => index % 2 == 0
                ? PostScopeAsync(admin, warden, hostel: app.HostelA)
                : PostScopeAsync(admin, warden, branch: app.BranchA)).ToList();
            var competing = round % 2 == 0
                ? superAdmin.PutAsJsonAsync("/api/User/assign-role", new { UserId = warden.UserId, RoleId = accountantRole })
                : superAdmin.PatchAsync($"/api/User/{warden.UserId}/deactivate", null);
            var responses = await Task.WhenAll(assigns.Append(competing));

            Assert.All(responses.Take(6), response =>
                Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict,
                    $"round {round}: unexpected {(int)response.StatusCode}"));
            Assert.Equal(HttpStatusCode.OK, responses[6].StatusCode);

            var rows = await RowsAsync();
            var audits = await AuditsAsync();
            Assert.Equal(responses.Take(6).Count(response => response.StatusCode == HttpStatusCode.OK), rows.Count);
            Assert.Equal(rows.Count, audits.Count(item => item.ActionName == "AssignAccessScope"));
            // Scopes are only ever granted for the role the user held when the assignment ran.
            Assert.All(rows, row => Assert.Equal(warden.RoleId, row.RoleId));
            Assert.Equal(rows.Count, rows.Select(row => (row.HostelId, row.BranchId)).Distinct().Count());
            Assert.All(responses, response => response.Dispose());
        }
    }

    [Fact]
    public async Task One_tenants_held_lock_does_not_block_another_tenant_and_no_data_crosses_over()
    {
        await using var app = await StartAsync();
        var warden = fixture.Data.Users["warden-a"];
        using var adminA = await app.ClientAsync("admin-a");
        using var ownerB = await app.ClientAsync("superadmin-b");
        await using var held = await HoldTenantLockAsync(fixture.Data.TenantA.TenantId);

        var pendingA = PostScopeAsync(adminA, warden, hostel: app.HostelA);
        // Tenant B is not queued behind tenant A's lock, and cannot see or touch tenant A data.
        var crossTenant = await PostScopeAsync(ownerB, warden, hostel: app.HostelA).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(HttpStatusCode.NotFound, crossTenant.StatusCode);
        using var listB = await ownerB.GetAsync(Url + "?includeRevoked=true").WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(HttpStatusCode.OK, listB.StatusCode);
        Assert.False(pendingA.IsCompleted);

        await held.CommitAsync();
        using var done = await pendingA.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal(HttpStatusCode.OK, done.StatusCode);
        var row = Assert.Single(await RowsAsync());
        Assert.Equal(fixture.Data.TenantA.TenantId, row.TenantId);
        Assert.Single(await AuditsAsync());
        Assert.Empty(await ListAsync(ownerB, "?includeRevoked=true"));
    }

    [Fact]
    public async Task An_audit_failure_rolls_back_an_assignment_and_a_revocation()
    {
        await using var app = await StartAsync();
        var warden = fixture.Data.Users["warden-a"];
        using var good = await app.ClientAsync("admin-a");
        await using var failing = app.Configured.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IAuditLogService>();
            services.AddScoped<IAuditLogService, FailingAudit>();
        }));
        using var bad = failing.CreateClient();
        bad.DefaultRequestHeaders.Authorization = good.DefaultRequestHeaders.Authorization;

        Assert.Equal(HttpStatusCode.InternalServerError, (await PostScopeAsync(bad, warden, hostel: app.HostelA)).StatusCode);
        Assert.Empty(await RowsAsync());

        var id = (await AssignOkAsync(good, warden, hostel: app.HostelA)).GetProperty("accessScopeId").GetInt64();
        Assert.Equal(HttpStatusCode.InternalServerError, (await bad.PostAsync($"{Url}/{id}/revoke", null)).StatusCode);

        Assert.Null((await RowsAsync()).Single().RevokedAtUtc);
        Assert.Null((await RowsAsync()).Single().RevokedByUserId);
        Assert.Single(await AuditsAsync());
    }

    [Fact]
    public async Task Readiness_reports_unmapped_and_stale_users_without_inferring_or_creating_anything()
    {
        await using var app = await StartAsync();
        using var client = await app.ClientAsync("admin-a");
        var warden = fixture.Data.Users["warden-a"];
        var accountant = fixture.Data.Users["accountant-a"];
        var custom = await AddCustomRoleUserAsync("FLOOR_LEAD", grantEverything: false);
        // A staff record placed in the branch is not a login mapping and must not be treated as one.
        await using (var context = fixture.CreateDbContextForTenant(fixture.Data.TenantA.TenantId))
        {
            context.Staff.Add(new Staff
            {
                TenantId = fixture.Data.TenantA.TenantId, BranchId = app.BranchA, EmployeeCode = "T-EMP-1",
                FullName = warden.FullName, IsActive = true, CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        var before = await ReadinessAsync(client);
        Assert.False(before.GetProperty("scopesEnforced").GetBoolean());
        Assert.Equal(
            new[] { warden.UserId, accountant.UserId, custom.UserId }.Order(),
            before.GetProperty("usersWithoutScope").EnumerateArray().Select(item => item.GetProperty("userId").GetInt64()).Order());
        Assert.Empty(before.GetProperty("staleScopes").EnumerateArray());
        Assert.Empty(await RowsAsync());

        await AssignOkAsync(client, warden, hostel: app.HostelA);
        await AssignOkAsync(client, accountant, branch: app.BranchA);
        var mapped = await ReadinessAsync(client);
        Assert.Equal(new[] { custom.UserId },
            mapped.GetProperty("usersWithoutScope").EnumerateArray().Select(item => item.GetProperty("userId").GetInt64()));
        Assert.Empty(mapped.GetProperty("staleScopes").EnumerateArray());

        await SetActiveAsync("\"Hostels\"", "HostelId", app.HostelA, false);
        await SetActiveAsync("users", "UserId", accountant.UserId, false);
        var stale = (await ReadinessAsync(client)).GetProperty("staleScopes").EnumerateArray()
            .ToDictionary(
                item => item.GetProperty("scope").GetProperty("userId").GetInt64(),
                item => item.GetProperty("reasons").EnumerateArray().Select(reason => reason.GetString()!).ToArray());
        Assert.Equal(["HostelInactive"], stale[warden.UserId]);
        Assert.Equal(["UserInactive"], stale[accountant.UserId]);
        Assert.Equal(2, (await RowsAsync()).Count);
        Assert.DoesNotContain(
            (await ReadinessAsync(client)).GetProperty("usersWithoutScope").EnumerateArray(),
            item => item.GetProperty("userId").GetInt64() == accountant.UserId);
    }

    [Fact]
    public async Task A_change_of_primary_role_leaves_the_scope_in_place_and_marks_it_stale()
    {
        await using var app = await StartAsync();
        using var client = await app.ClientAsync("admin-a");
        var warden = fixture.Data.Users["warden-a"];
        await AssignOkAsync(client, warden, branch: app.BranchA);

        await using (var context = fixture.CreateDbContext())
        {
            var accountantRole = fixture.Data.Users["accountant-a"].RoleId;
            await context.Users.IgnoreQueryFilters().Where(item => item.UserId == warden.UserId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.RoleId, accountantRole));
        }

        var readiness = await ReadinessAsync(client);
        var stale = Assert.Single(readiness.GetProperty("staleScopes").EnumerateArray());
        Assert.Equal(["PrimaryRoleChanged"], stale.GetProperty("reasons").EnumerateArray().Select(item => item.GetString()));
        Assert.Contains(readiness.GetProperty("usersWithoutScope").EnumerateArray(),
            item => item.GetProperty("userId").GetInt64() == warden.UserId);
        Assert.Single(await RowsAsync());
        // The old-role scope cannot be reused for the new role.
        Assert.Equal(HttpStatusCode.Conflict,
            (await PostScopeAsync(client, warden, branch: app.BranchA, roleId: warden.RoleId)).StatusCode);
    }

    [Fact]
    public async Task Recording_scopes_changes_no_access_role_or_permission_and_staff_correction_stays_disabled()
    {
        await using var app = await StartAsync();
        var warden = fixture.Data.Users["warden-a"];
        using var admin = await app.ClientAsync("admin-a");
        using var wardenClient = await app.ClientAsync("warden-a");
        var grantsBefore = await CountAsync("SELECT count(*) FROM \"RolePermissionGrants\"");
        var definitionsBefore = await CountAsync("SELECT count(*) FROM \"PermissionDefinitions\"");
        var rolesBefore = await ScalarAsync("SELECT string_agg(\"UserId\" || ':' || \"RoleId\", ',' ORDER BY \"UserId\") FROM users");
        var hostelsBefore = await wardenClient.GetStringAsync("/api/Hostel");
        var wardenBefore = await StatusesAsync(wardenClient);

        await AssignOkAsync(admin, warden, branch: app.BranchA);

        Assert.Equal(HttpStatusCode.OK, (await wardenClient.GetAsync("/api/Hostel")).StatusCode);
        Assert.Equal(hostelsBefore, await wardenClient.GetStringAsync("/api/Hostel"));
        Assert.Equal(wardenBefore, await StatusesAsync(wardenClient));
        // A mapped warden is still not an owner: correction and scope management stay closed.
        Assert.Equal(HttpStatusCode.Forbidden, (await wardenClient.PostAsJsonAsync("/api/Attendance/1/corrections",
            new { IsPresent = false, Reason = "x", ExpectedVersion = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await wardenClient.GetAsync(Url)).StatusCode);
        Assert.Equal(grantsBefore, await CountAsync("SELECT count(*) FROM \"RolePermissionGrants\""));
        Assert.Equal(definitionsBefore, await CountAsync("SELECT count(*) FROM \"PermissionDefinitions\""));
        Assert.Equal(rolesBefore, await ScalarAsync("SELECT string_agg(\"UserId\" || ':' || \"RoleId\", ',' ORDER BY \"UserId\") FROM users"));
    }

    private async Task AssertForbiddenEverywhereAsync(HttpClient client, long scopeId, App app)
    {
        var warden = fixture.Data.Users["warden-a"];
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url + "/readiness")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostScopeAsync(client, warden, branch: app.BranchA)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"{Url}/{scopeId}/revoke", null)).StatusCode);
    }

    private async Task<App> StartAsync()
    {
        await fixture.ResetAndSeedAsync();
        var data = fixture.Data;
        var hostel = await fixture.LinkBranchToHostelAsync(data.TenantA.TenantId, data.StudentA.BranchId);
        var factory = new ApiFactory(fixture.ConnectionString);
        return new App(factory, factory.WithWebHostBuilder(_ => { }), data.Users, hostel, data.StudentA.BranchId);
    }

    private sealed class App(
        ApiFactory factory, WebApplicationFactory<Program> configured, Dictionary<string, User> users,
        long hostelA, long branchA) : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Configured => configured;
        public long HostelA => hostelA;
        public long BranchA => branchA;

        public Task<HttpClient> ClientAsync(string username) => ClientForAsync(users[username]);

        public async Task<HttpClient> ClientForAsync(User user)
        {
            var token = await TestJwtTokenFactory.CreateAccessTokenAsync(factory.Services, user);
            var client = configured.CreateClient();
            client.DefaultRequestHeaders.Authorization = new("Bearer", token);
            return client;
        }

        public async ValueTask DisposeAsync()
        {
            await configured.DisposeAsync();
            factory.Dispose();
        }
    }

    private Task<HttpResponseMessage> PostScopeAsync(
        HttpClient client, User user, long? hostel = null, long? branch = null, long? roleId = null) =>
        client.PostAsJsonAsync(Url, new
        {
            UserId = user.UserId, RoleId = roleId ?? user.RoleId, HostelId = hostel, BranchId = branch
        });

    private async Task<JsonElement> AssignOkAsync(HttpClient client, User user, long? hostel = null, long? branch = null)
    {
        using var response = await PostScopeAsync(client, user, hostel, branch);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{(int)response.StatusCode} {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("data").Clone();
    }

    private static async Task<List<JsonElement>> ListAsync(HttpClient client, string query)
    {
        using var json = JsonDocument.Parse(await client.GetStringAsync(Url + query));
        return json.RootElement.GetProperty("data").EnumerateArray().Select(item => item.Clone()).ToList();
    }

    private static async Task<JsonElement> ReadinessAsync(HttpClient client)
    {
        using var json = JsonDocument.Parse(await client.GetStringAsync(Url + "/readiness"));
        return json.RootElement.GetProperty("data").Clone();
    }

    private static async Task<string> StatusesAsync(HttpClient client)
    {
        var codes = new List<string>();
        foreach (var path in new[] { "/api/Hostel", "/api/Branch", "/api/Student", "/api/Attendance/analytics/summary" })
        {
            using var response = await client.GetAsync(path);
            codes.Add($"{path}={(int)response.StatusCode}");
        }

        return string.Join(",", codes);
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

    // A separate open transaction that keeps its row locks until it is committed.
    private sealed class HeldTransaction(Npgsql.NpgsqlConnection connection, Npgsql.NpgsqlTransaction transaction)
        : IAsyncDisposable
    {
        public async Task ExecuteAsync(string sql)
        {
            await using var command = new Npgsql.NpgsqlCommand(sql, connection, transaction);
            // A SELECT reports -1; an UPDATE that matched nothing would report 0.
            Assert.NotEqual(0, await command.ExecuteNonQueryAsync());
        }

        public Task CommitAsync() => transaction.CommitAsync();

        public async ValueTask DisposeAsync()
        {
            await transaction.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    private async Task<HeldTransaction> HoldTransactionAsync()
    {
        var connection = new Npgsql.NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        return new HeldTransaction(connection, await connection.BeginTransactionAsync());
    }

    // The same row lock that role changes and deactivations take (SubscriptionRepository.LockTenantAsync).
    private async Task<HeldTransaction> HoldTenantLockAsync(long tenantId)
    {
        var held = await HoldTransactionAsync();
        await held.ExecuteAsync($"SELECT 1 FROM tenants WHERE \"TenantId\" = {tenantId} FOR UPDATE");
        return held;
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new Npgsql.NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new Npgsql.NpgsqlCommand(sql, connection);
        Assert.Equal(1, await command.ExecuteNonQueryAsync());
    }

    // Every scope row (including revocation columns) and every scope audit entry, as one comparable value.
    private async Task<string> StateAsync()
    {
        var rows = (await RowsAsync()).Select(item =>
            $"{item.UserAccessScopeId}:{item.UserId}:{item.RoleId}:{item.HostelId}:{item.BranchId}:" +
            $"{item.GrantedByUserId}:{item.GrantedAtUtc:O}:{item.RevokedByUserId}:{item.RevokedAtUtc:O}");
        var audits = (await AuditsAsync()).Select(item => $"{item.AuditLogId}:{item.ActionName}");
        return string.Join("|", rows) + "#" + string.Join("|", audits);
    }

    private async Task<List<HttpStatusCode>> OwnerOperationStatusesAsync(
        HttpClient client, long scopeId, App app, User target)
    {
        var statuses = new List<HttpStatusCode>();
        using (var list = await client.GetAsync(Url)) statuses.Add(list.StatusCode);
        using (var readiness = await client.GetAsync(Url + "/readiness")) statuses.Add(readiness.StatusCode);
        using (var assignHostel = await PostScopeAsync(client, target, hostel: app.HostelA, branch: null, roleId: null))
            statuses.Add(assignHostel.StatusCode);
        using (var assignBranch = await PostScopeAsync(client, target, hostel: null, branch: app.BranchA, roleId: null))
            statuses.Add(assignBranch.StatusCode);
        using (var revoke = await client.PostAsync($"{Url}/{scopeId}/revoke", null)) statuses.Add(revoke.StatusCode);
        return statuses;
    }

    private async Task AssertOwnerOperationsDeniedAsync(
        HttpClient client, long scopeId, App app, User target, HttpStatusCode expected)
    {
        var statuses = await OwnerOperationStatusesAsync(client, scopeId, app, target);
        Assert.All(statuses, status => Assert.Equal(expected, status));
    }

    private async Task SetActiveAsync(string table, string key, long id, bool active)
    {
        await using var connection = new Npgsql.NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new Npgsql.NpgsqlCommand(
            $"UPDATE {table} SET \"IsActive\" = {(active ? "TRUE" : "FALSE")} WHERE \"{key}\" = {id}", connection);
        Assert.Equal(1, await command.ExecuteNonQueryAsync());
    }

    private async Task<long> CountAsync(string sql) => Convert.ToInt64(await ScalarObjectAsync(sql));

    private async Task<string> ScalarAsync(string sql) => (string)(await ScalarObjectAsync(sql))!;

    private async Task<object?> ScalarObjectAsync(string sql)
    {
        await using var connection = new Npgsql.NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new Npgsql.NpgsqlCommand(sql, connection);
        return await command.ExecuteScalarAsync();
    }

    private async Task<User> AddUserAsync(long tenantId, string username, string roleCode, bool isCustomRole = false)
    {
        await using var context = fixture.CreateDbContext();
        var role = isCustomRole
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

    /// <summary>A tenant custom role; optionally holding every permission code the platform defines.</summary>
    private async Task<User> AddCustomRoleUserAsync(string code, bool grantEverything)
    {
        var tenantId = fixture.Data.TenantA.TenantId;
        var user = await AddUserAsync(tenantId, code.ToLowerInvariant(), code, isCustomRole: true);
        if (grantEverything)
        {
            await using var context = fixture.CreateDbContext();
            var codes = await context.PermissionDefinitions.Select(item => item.Code).ToListAsync();
            context.RolePermissionGrants.AddRange(codes.Select(permission => new RolePermissionGrant
            {
                TenantId = tenantId, RoleId = user.RoleId, PermissionCode = permission
            }));
            await context.SaveChangesAsync();
        }

        return user;
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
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
