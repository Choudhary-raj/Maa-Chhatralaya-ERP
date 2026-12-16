using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.DTOs.Branches;
using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Hostel and Branch reactivation: reactivating a hostel changes only the hostel; branches
/// are reactivated manually, one by one, and only while their parent hostel is active.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class HostelBranchReactivationApiTests
{
    private readonly PostgresFixture _fixture;

    public HostelBranchReactivationApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    // ---------------------------------------------------------------- Hostel

    [Fact]
    public async Task Hostel_reactivate_activates_only_the_hostel_and_child_branches_stay_inactive()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Reactivate Hostel", isActive: false);
        var mainBranchId = await AddBranchAsync(
            tenantId, hostelId, "RH-MAIN", isActive: false, isMainBranch: true);
        var childBranchId = await AddBranchAsync(tenantId, hostelId, "RH-CHILD", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Hostel Reactivated Successfully", await response.Content.ReadAsStringAsync());
        await using var context = _fixture.CreateDbContext();
        Assert.True((await context.Hostels.IgnoreQueryFilters()
            .SingleAsync(x => x.HostelId == hostelId)).IsActive);
        var main = await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == mainBranchId);
        Assert.False(main.IsActive);
        Assert.True(main.IsMainBranch);
        Assert.Equal(hostelId, main.HostelId);
        Assert.False((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == childBranchId)).IsActive);
    }

    [Fact]
    public async Task Hostel_reactivate_writes_exactly_one_hostel_audit_entry()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Audit Reactivate Hostel", isActive: false);
        await AddBranchAsync(tenantId, hostelId, "AR-MAIN", isActive: false, isMainBranch: true);
        await AddBranchAsync(tenantId, hostelId, "AR-CHILD", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null)).StatusCode);

        await using var context = _fixture.CreateDbContext();
        var audit = await context.AuditLogs.IgnoreQueryFilters()
            .SingleAsync(x => x.ActionName == "Reactivate");
        Assert.Equal("Hostel", audit.ModuleName);
        Assert.Equal("Hostel", audit.EntityName);
        Assert.Equal(hostelId, audit.EntityId);
        Assert.Equal(tenantId, audit.TenantId);
        Assert.Contains("child branches remain inactive", audit.Description);
        Assert.Contains("inactive child branches: 2", audit.Description);
        Assert.Equal(0, await context.AuditLogs.IgnoreQueryFilters()
            .CountAsync(x => x.EntityName == "Branch"));
    }

    [Fact]
    public async Task Hostel_reactivate_of_an_active_hostel_is_ok_and_adds_no_audit()
    {
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(_fixture.Data.TenantA.TenantId, "Already Active Hostel");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, await CountReactivateAuditsAsync());
        await using var context = _fixture.CreateDbContext();
        Assert.True((await context.Hostels.IgnoreQueryFilters()
            .SingleAsync(x => x.HostelId == hostelId)).IsActive);
    }

    [Fact]
    public async Task Repeated_hostel_reactivate_audits_only_the_first_state_change()
    {
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(
            _fixture.Data.TenantA.TenantId, "Repeat Reactivate Hostel", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null)).StatusCode);

        Assert.Equal(1, await CountReactivateAuditsAsync());
    }

    [Fact]
    public async Task Hostel_reactivate_of_an_unknown_hostel_is_not_found()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync($"/api/Hostel/{long.MaxValue}/reactivate", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, await CountReactivateAuditsAsync());
    }

    [Fact]
    public async Task Hostel_reactivate_cannot_reach_another_tenants_hostel()
    {
        await _fixture.ResetAndSeedAsync();
        var foreignHostelId = await AddHostelAsync(
            _fixture.Data.TenantB.TenantId, "Tenant B Inactive Hostel", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var foreign = await client.PatchAsync($"/api/Hostel/{foreignHostelId}/reactivate", null);
        var missing = await client.PatchAsync($"/api/Hostel/{long.MaxValue}/reactivate", null);

        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(
            WithoutTraceId(await missing.Content.ReadAsStringAsync()),
            WithoutTraceId(await foreign.Content.ReadAsStringAsync()));
        await using var context = _fixture.CreateDbContext();
        Assert.False((await context.Hostels.IgnoreQueryFilters()
            .SingleAsync(x => x.HostelId == foreignHostelId)).IsActive);
        Assert.Equal(0, await CountReactivateAuditsAsync());
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Hostel_reactivate_is_limited_to_super_admin_and_admin(
        string username,
        HttpStatusCode expected)
    {
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(
            _fixture.Data.TenantA.TenantId, "Role Hostel", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users[username]);

        var response = await client.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null);

        Assert.Equal(expected, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.Equal(
            expected == HttpStatusCode.OK,
            (await context.Hostels.IgnoreQueryFilters()
                .SingleAsync(x => x.HostelId == hostelId)).IsActive);
        Assert.Equal(expected == HttpStatusCode.OK ? 1 : 0, await CountReactivateAuditsAsync());
    }

    [Fact]
    public async Task Hostel_reactivate_requires_authentication()
    {
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(
            _fixture.Data.TenantA.TenantId, "Anonymous Hostel", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var response = await client.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.False((await context.Hostels.IgnoreQueryFilters()
            .SingleAsync(x => x.HostelId == hostelId)).IsActive);
    }

    [Fact]
    public async Task Hostel_deactivate_reactivate_deactivate_round_trip_cascades_only_active_branches()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Round Trip Hostel");
        var mainBranchId = await AddBranchAsync(
            tenantId, hostelId, "RT-MAIN", isActive: true, isMainBranch: true);
        var childBranchId = await AddBranchAsync(tenantId, hostelId, "RT-CHILD", isActive: true);
        string nameBefore, codeBefore, addressBefore;
        await using (var before = _fixture.CreateDbContext())
        {
            var hostel = await before.Hostels.IgnoreQueryFilters()
                .SingleAsync(x => x.HostelId == hostelId);
            (nameBefore, codeBefore, addressBefore) =
                (hostel.HostelName, hostel.HostelCode, hostel.Address);
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Branch/{childBranchId}/reactivate", null)).StatusCode);
        var lastAuditBeforeSecondDeactivation = await MaxAuditIdAsync();
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/deactivate", null)).StatusCode);

        await using var context = _fixture.CreateDbContext();
        var hostelAfter = await context.Hostels.IgnoreQueryFilters()
            .SingleAsync(x => x.HostelId == hostelId);
        Assert.False(hostelAfter.IsActive);
        Assert.Equal(nameBefore, hostelAfter.HostelName);
        Assert.Equal(codeBefore, hostelAfter.HostelCode);
        Assert.Equal(addressBefore, hostelAfter.Address);
        Assert.False((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == mainBranchId)).IsActive);
        Assert.False((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == childBranchId)).IsActive);
        var secondCascade = await context.AuditLogs.IgnoreQueryFilters()
            .Where(x => x.AuditLogId > lastAuditBeforeSecondDeactivation)
            .OrderBy(x => x.AuditLogId)
            .Select(x => new { x.EntityName, x.ActionName, x.EntityId })
            .ToListAsync();
        Assert.Equal(
            new[]
            {
                new { EntityName = "Branch", ActionName = "Deactivate", EntityId = childBranchId },
                new { EntityName = "Hostel", ActionName = "Deactivate", EntityId = hostelId }
            },
            secondCascade);
    }

    [Fact]
    public async Task Hostel_reactivate_preserves_students_rooms_beds_and_allocations()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var branchId = _fixture.Data.StudentA.BranchId;
        var hostelId = await AddHostelAsync(tenantId, "History Reactivate Hostel");
        await using (var link = _fixture.CreateDbContext())
        {
            await link.Branches.IgnoreQueryFilters()
                .Where(x => x.BranchId == branchId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.HostelId, hostelId));
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/deactivate", null)).StatusCode);
        var before = await SnapshotHistoryAsync(tenantId);

        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null)).StatusCode);

        Assert.Equal(before, await SnapshotHistoryAsync(tenantId));
        await using var context = _fixture.CreateDbContext();
        Assert.False((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == branchId)).IsActive);
    }

    // ---------------------------------------------------------------- Branch

    [Fact]
    public async Task Branch_reactivate_under_an_active_hostel_activates_and_audits()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Active Parent Hostel");
        var branchId = await AddBranchAsync(tenantId, hostelId, "BR-REACT", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync($"/api/Branch/{branchId}/reactivate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<bool>>();
        Assert.NotNull(body);
        Assert.True(body.Success);
        Assert.Equal("Branch reactivated successfully.", body.Message);
        await using var context = _fixture.CreateDbContext();
        Assert.True((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == branchId)).IsActive);
        var audit = await context.AuditLogs.IgnoreQueryFilters()
            .SingleAsync(x => x.ActionName == "Reactivate");
        Assert.Equal("Branch", audit.ModuleName);
        Assert.Equal("Branch", audit.EntityName);
        Assert.Equal(branchId, audit.EntityId);
        Assert.Equal(tenantId, audit.TenantId);
        Assert.Contains("BR-REACT", audit.Description);
        Assert.Contains($"hostel {hostelId}", audit.Description);
    }

    [Fact]
    public async Task Branch_reactivate_under_an_inactive_hostel_is_rejected_without_change()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Inactive Parent Hostel", isActive: false);
        var branchId = await AddBranchAsync(tenantId, hostelId, "BR-BLOCKED", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync($"/api/Branch/{branchId}/reactivate", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("Hostel is inactive.", await response.Content.ReadAsStringAsync());
        await using var context = _fixture.CreateDbContext();
        Assert.False((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == branchId)).IsActive);
        Assert.False((await context.Hostels.IgnoreQueryFilters()
            .SingleAsync(x => x.HostelId == hostelId)).IsActive);
        Assert.Equal(0, await CountReactivateAuditsAsync());
    }

    [Fact]
    public async Task Branch_reactivate_of_an_active_branch_is_ok_and_adds_no_audit()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Idempotent Branch Hostel");
        var branchId = await AddBranchAsync(tenantId, hostelId, "BR-ACTIVE", isActive: true);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Branch/{branchId}/reactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Branch/{branchId}/reactivate", null)).StatusCode);

        Assert.Equal(0, await CountReactivateAuditsAsync());
    }

    [Fact]
    public async Task Main_branch_reactivate_keeps_its_main_branch_identity()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Main Identity Hostel");
        var mainBranchId = await AddBranchAsync(
            tenantId, hostelId, "MI-MAIN", isActive: false, isMainBranch: true);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync($"/api/Branch/{mainBranchId}/reactivate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        var main = await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == mainBranchId);
        Assert.True(main.IsActive);
        Assert.True(main.IsMainBranch);
        Assert.Equal(hostelId, main.HostelId);
        Assert.Equal(1, await CountReactivateAuditsAsync());
    }

    [Fact]
    public async Task Non_main_branch_reactivate_is_allowed_while_the_main_branch_is_inactive()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Main Inactive Hostel");
        var mainBranchId = await AddBranchAsync(
            tenantId, hostelId, "MX-MAIN", isActive: false, isMainBranch: true);
        var childBranchId = await AddBranchAsync(tenantId, hostelId, "MX-CHILD", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync($"/api/Branch/{childBranchId}/reactivate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.True((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == childBranchId)).IsActive);
        Assert.False((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == mainBranchId)).IsActive);
    }

    [Fact]
    public async Task Legacy_branch_without_hostel_can_be_reactivated_without_parent_check()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var legacyBranchId = await AddBranchAsync(tenantId, null, "LEGACY", isActive: false);
        // An inactive hostel in the tenant must not influence a branch without a hostel.
        await AddHostelAsync(tenantId, "Unrelated Inactive Hostel", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync($"/api/Branch/{legacyBranchId}/reactivate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        var branch = await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == legacyBranchId);
        Assert.True(branch.IsActive);
        Assert.Null(branch.HostelId);
        Assert.False(branch.IsMainBranch);
        var audit = await context.AuditLogs.IgnoreQueryFilters()
            .SingleAsync(x => x.ActionName == "Reactivate");
        Assert.Equal(legacyBranchId, audit.EntityId);
        Assert.DoesNotContain("hostel", audit.Description);
    }

    [Fact]
    public async Task Branch_reactivate_cannot_reach_another_tenants_branch()
    {
        await _fixture.ResetAndSeedAsync();
        var foreignTenantId = _fixture.Data.TenantB.TenantId;
        var foreignHostelId = await AddHostelAsync(foreignTenantId, "Tenant B Branch Hostel");
        var foreignBranchId = await AddBranchAsync(
            foreignTenantId, foreignHostelId, "FOREIGN-R", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var foreign = await client.PatchAsync($"/api/Branch/{foreignBranchId}/reactivate", null);
        var missing = await client.PatchAsync($"/api/Branch/{long.MaxValue}/reactivate", null);

        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(
            WithoutTraceId(await missing.Content.ReadAsStringAsync()),
            WithoutTraceId(await foreign.Content.ReadAsStringAsync()));
        await using var context = _fixture.CreateDbContext();
        Assert.False((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == foreignBranchId)).IsActive);
        Assert.Equal(0, await CountReactivateAuditsAsync());
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Branch_reactivate_is_limited_to_super_admin_and_admin(
        string username,
        HttpStatusCode expected)
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Branch Role Hostel");
        var branchId = await AddBranchAsync(tenantId, hostelId, "BR-ROLE", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users[username]);

        var response = await client.PatchAsync($"/api/Branch/{branchId}/reactivate", null);

        Assert.Equal(expected, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.Equal(
            expected == HttpStatusCode.OK,
            (await context.Branches.IgnoreQueryFilters()
                .SingleAsync(x => x.BranchId == branchId)).IsActive);
        Assert.Equal(expected == HttpStatusCode.OK ? 1 : 0, await CountReactivateAuditsAsync());
    }

    [Fact]
    public async Task Branch_reactivate_requires_authentication()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Anonymous Branch Hostel");
        var branchId = await AddBranchAsync(tenantId, hostelId, "BR-ANON", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var response = await client.PatchAsync($"/api/Branch/{branchId}/reactivate", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.False((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == branchId)).IsActive);
    }

    [Fact]
    public async Task Branch_reactivate_preserves_students_rooms_beds_and_allocations()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var branchId = _fixture.Data.StudentA.BranchId;
        await using (var setup = _fixture.CreateDbContext())
        {
            await setup.Branches.IgnoreQueryFilters()
                .Where(x => x.BranchId == branchId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
        }

        var before = await SnapshotHistoryAsync(tenantId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Branch/{branchId}/reactivate", null)).StatusCode);

        Assert.Equal(before, await SnapshotHistoryAsync(tenantId));
        await using var context = _fixture.CreateDbContext();
        Assert.True((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == branchId)).IsActive);
    }

    [Fact]
    public async Task Branch_reactivate_is_allowed_for_a_tenant_at_its_branch_limit()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        // Plan 1 allows one non-main branch; the seeded legacy branch already uses it.
        var assignment = await client.PostAsJsonAsync(
            $"/api/subscriptions/tenants/{tenantId}/plan",
            new { planId = 1, reason = "Verify reactivation is not a quota-consuming create." });
        Assert.Equal(HttpStatusCode.NoContent, assignment.StatusCode);
        var legacyBranchId = _fixture.Data.StudentA.BranchId;
        await using (var setup = _fixture.CreateDbContext())
        {
            await setup.Branches.IgnoreQueryFilters()
                .Where(x => x.BranchId == legacyBranchId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
        }

        var hostelId = await AddHostelAsync(tenantId, "Quota Limit Hostel");
        var blockedCreate = await client.PostAsJsonAsync("/api/Branch", new
        {
            HostelId = hostelId,
            BranchCode = "OVER-QUOTA",
            BranchName = "Over Quota Branch"
        });
        Assert.Equal(HttpStatusCode.Conflict, blockedCreate.StatusCode);

        var response = await client.PatchAsync($"/api/Branch/{legacyBranchId}/reactivate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.True((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == legacyBranchId)).IsActive);
    }

    [Fact]
    public async Task Branch_reactivate_succeeds_after_parent_hostel_is_reactivated()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Sequenced Hostel", isActive: false);
        var branchId = await AddBranchAsync(tenantId, hostelId, "SEQ", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.Conflict,
            (await client.PatchAsync($"/api/Branch/{branchId}/reactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Branch/{branchId}/reactivate", null)).StatusCode);

        await using var context = _fixture.CreateDbContext();
        Assert.True((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == branchId)).IsActive);
        var audits = await context.AuditLogs.IgnoreQueryFilters()
            .Where(x => x.ActionName == "Reactivate")
            .OrderBy(x => x.AuditLogId)
            .Select(x => new { x.EntityName, x.EntityId })
            .ToListAsync();
        Assert.Equal(
            new[]
            {
                new { EntityName = "Hostel", EntityId = hostelId },
                new { EntityName = "Branch", EntityId = branchId }
            },
            audits);
    }

    // ------------------------------------------------------------ Read model

    [Fact]
    public async Task Branch_responses_include_hostel_id_and_null_for_legacy_branches()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Read Model Hostel");
        var linkedBranchId = await AddBranchAsync(tenantId, hostelId, "RM-LINKED", isActive: true);
        var legacyBranchId = _fixture.Data.StudentA.BranchId;
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["warden-a"]);

        var list = await client.GetFromJsonAsync<ApiResponse<List<BranchResponse>>>("/api/Branch");
        Assert.NotNull(list);
        Assert.Equal(hostelId, list.Data!.Single(x => x.BranchId == linkedBranchId).HostelId);
        Assert.Null(list.Data!.Single(x => x.BranchId == legacyBranchId).HostelId);

        var linked = await client.GetFromJsonAsync<ApiResponse<BranchResponse>>(
            $"/api/Branch/{linkedBranchId}");
        var legacy = await client.GetFromJsonAsync<ApiResponse<BranchResponse>>(
            $"/api/Branch/{legacyBranchId}");
        Assert.Equal(hostelId, linked!.Data!.HostelId);
        Assert.Null(legacy!.Data!.HostelId);
    }

    // ----------------------------------------------------------- Concurrency

    [Fact]
    public async Task Concurrent_hostel_and_branch_operations_never_leave_an_active_branch_under_an_inactive_hostel()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Concurrency Hostel");
        await AddBranchAsync(tenantId, hostelId, "CC-MAIN", isActive: true, isMainBranch: true);
        var reactivationTargets = new List<long>();
        for (var i = 0; i < 3; i++)
        {
            reactivationTargets.Add(
                await AddBranchAsync(tenantId, hostelId, $"CC-R{i}", isActive: false));
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var hostelDeactivator = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        using var hostelReactivator = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        using var branchCreator = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        using var branchReactivator = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);

        for (var round = 0; round < 8; round++)
        {
            var target = reactivationTargets[round % reactivationTargets.Count];
            var operations = new List<Func<Task<HttpResponseMessage>>>
            {
                () => hostelDeactivator.PatchAsync($"/api/Hostel/{hostelId}/deactivate", null),
                () => hostelReactivator.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null),
                () => branchCreator.PostAsJsonAsync("/api/Branch", new
                {
                    HostelId = hostelId,
                    BranchCode = $"CC-NEW-{round}",
                    BranchName = $"Concurrent Branch {round}"
                }),
                () => branchReactivator.PatchAsync($"/api/Branch/{target}/reactivate", null)
            };
            // Rotate the start order so each round interleaves differently.
            var ordered = operations.Skip(round % 4).Concat(operations.Take(round % 4));

            var responses = await Task.WhenAll(ordered.Select(operation => operation()))
                .WaitAsync(TimeSpan.FromSeconds(60));

            foreach (var response in responses)
            {
                Assert.True(
                    response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict,
                    $"Round {round}: unexpected {(int)response.StatusCode} " +
                    await response.Content.ReadAsStringAsync());
                if (response.StatusCode == HttpStatusCode.Conflict)
                {
                    Assert.Contains("Hostel is inactive.", await response.Content.ReadAsStringAsync());
                }

                response.Dispose();
            }

            await using var context = _fixture.CreateDbContext();
            var hostelActive = (await context.Hostels.IgnoreQueryFilters()
                .SingleAsync(x => x.HostelId == hostelId)).IsActive;
            var activeBranches = await context.Branches.IgnoreQueryFilters()
                .CountAsync(x => x.HostelId == hostelId && x.IsActive);
            if (!hostelActive)
            {
                // The last state change was a deactivation, which cascades every active
                // branch; any later create/reactivate must have been rejected.
                Assert.Equal(0, activeBranches);
            }

            // Leave the target inactive again for a later round, without going through the API.
            await context.Branches.IgnoreQueryFilters()
                .Where(x => x.BranchId == target)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
        }

        await using var final = _fixture.CreateDbContext();
        var branchReactivationAudits = await final.AuditLogs.IgnoreQueryFilters()
            .CountAsync(x => x.EntityName == "Branch" && x.ActionName == "Reactivate");
        var branchCreateAudits = await final.AuditLogs.IgnoreQueryFilters()
            .CountAsync(x => x.EntityName == "Branch" && x.ActionName == "Create");
        var createdBranches = await final.Branches.IgnoreQueryFilters()
            .CountAsync(x => x.HostelId == hostelId && x.BranchCode.StartsWith("CC-NEW-"));
        Assert.InRange(branchReactivationAudits, 0, 8);
        Assert.Equal(createdBranches, branchCreateAudits);
    }

    [Fact]
    public async Task Concurrent_double_branch_reactivate_is_audited_exactly_once()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Double Reactivate Hostel");
        var branchId = await AddBranchAsync(tenantId, hostelId, "DOUBLE", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var first = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        using var second = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);

        for (var round = 1; round <= 5; round++)
        {
            var responses = await Task.WhenAll(
                    first.PatchAsync($"/api/Branch/{branchId}/reactivate", null),
                    second.PatchAsync($"/api/Branch/{branchId}/reactivate", null))
                .WaitAsync(TimeSpan.FromSeconds(60));

            Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
            await using var context = _fixture.CreateDbContext();
            Assert.True((await context.Branches.IgnoreQueryFilters()
                .SingleAsync(x => x.BranchId == branchId)).IsActive);
            Assert.Equal(round, await context.AuditLogs.IgnoreQueryFilters()
                .CountAsync(x => x.ActionName == "Reactivate" && x.EntityId == branchId));
            await context.Branches.IgnoreQueryFilters()
                .Where(x => x.BranchId == branchId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
        }
    }

    [Fact]
    public async Task Concurrent_double_hostel_reactivate_is_audited_exactly_once()
    {
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(
            _fixture.Data.TenantA.TenantId, "Double Hostel Reactivate", isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var first = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        using var second = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);

        var responses = await Task.WhenAll(
                first.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null),
                second.PatchAsync($"/api/Hostel/{hostelId}/reactivate", null))
            .WaitAsync(TimeSpan.FromSeconds(60));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(1, await CountReactivateAuditsAsync());
    }

    // --------------------------------------------------------------- Helpers

    private async Task<string> SnapshotHistoryAsync(long tenantId)
    {
        await using var context = _fixture.CreateDbContext();
        var students = await context.Students.IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId).OrderBy(x => x.StudentId)
            .Select(x => $"{x.StudentId}:{x.BranchId}:{x.RoomId}:{x.BedId}:{x.IsActive}")
            .ToListAsync();
        var rooms = await context.Rooms.IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId).OrderBy(x => x.RoomId)
            .Select(x => $"{x.RoomId}:{x.BranchId}:{x.IsActive}")
            .ToListAsync();
        var beds = await context.Beds.IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId).OrderBy(x => x.BedId)
            .Select(x => $"{x.BedId}:{x.RoomId}:{x.IsOccupied}:{x.IsActive}")
            .ToListAsync();
        var allocations = await context.BedAllocations.IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId).OrderBy(x => x.AllocationId)
            .Select(x => $"{x.AllocationId}:{x.StudentId}:{x.BedId}:{x.IsActive}")
            .ToListAsync();
        Assert.NotEmpty(students);
        Assert.NotEmpty(rooms);
        Assert.NotEmpty(beds);
        return string.Join("|", students.Concat(rooms).Concat(beds).Concat(allocations));
    }

    private static string WithoutTraceId(string body) =>
        System.Text.RegularExpressions.Regex.Replace(
            body,
            "\"TraceId\":\"[^\"]*\"",
            "",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    private async Task<int> CountReactivateAuditsAsync()
    {
        await using var context = _fixture.CreateDbContext();
        return await context.AuditLogs.IgnoreQueryFilters()
            .CountAsync(x => x.ActionName == "Reactivate");
    }

    private async Task<long> MaxAuditIdAsync()
    {
        await using var context = _fixture.CreateDbContext();
        return await context.AuditLogs.IgnoreQueryFilters()
            .Select(x => (long?)x.AuditLogId)
            .MaxAsync() ?? 0;
    }

    private async Task<long> AddHostelAsync(long tenantId, string name, bool isActive = true)
    {
        await using var context = _fixture.CreateDbContext();
        var hostel = new Hostel
        {
            TenantId = tenantId,
            HostelName = name,
            HostelCode = $"H-{Guid.NewGuid():N}",
            Address = "Test address",
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow
        };
        context.Hostels.Add(hostel);
        await context.SaveChangesAsync();
        return hostel.HostelId;
    }

    private async Task<long> AddBranchAsync(
        long tenantId,
        long? hostelId,
        string code,
        bool isActive,
        bool isMainBranch = false)
    {
        await using var context = _fixture.CreateDbContext();
        var branch = new Branch
        {
            TenantId = tenantId,
            HostelId = hostelId,
            BranchCode = code,
            BranchName = $"{code} Branch",
            IsActive = isActive,
            IsMainBranch = isMainBranch,
            CreatedAt = DateTime.UtcNow
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        return branch.BranchId;
    }
}
