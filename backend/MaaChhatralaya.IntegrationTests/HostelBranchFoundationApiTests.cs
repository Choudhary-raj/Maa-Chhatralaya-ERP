using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Hostel to Branch foundation, Phase 2 (code release 1): branch creation requires an
/// active hostel of the caller's tenant, and hostel deactivation cascades to child branches.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class HostelBranchFoundationApiTests
{
    private readonly PostgresFixture _fixture;

    public HostelBranchFoundationApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Branch_create_links_an_active_hostel_of_the_same_tenant_and_audits()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Phase Two Hostel");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Branch", new
        {
            HostelId = hostelId,
            BranchCode = "P2",
            BranchName = "Phase Two Branch"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        var branch = await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchCode == "P2");
        Assert.Equal(tenantId, branch.TenantId);
        Assert.Equal(hostelId, branch.HostelId);
        Assert.True(branch.IsActive);
        var audit = await context.AuditLogs.IgnoreQueryFilters()
            .SingleAsync(x => x.EntityName == "Branch" && x.EntityId == branch.BranchId);
        Assert.Equal("Create", audit.ActionName);
        Assert.Equal(tenantId, audit.TenantId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0L)]
    [InlineData(-5L)]
    public async Task Branch_create_without_a_valid_hostel_id_is_a_bad_request(long? hostelId)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Branch", new
        {
            HostelId = hostelId,
            BranchCode = "NOHOSTEL",
            BranchName = "No Hostel Branch"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertBranchNotCreatedAsync("NOHOSTEL");
    }

    [Fact]
    public async Task Branch_create_with_an_unknown_hostel_is_not_found()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Branch", new
        {
            HostelId = long.MaxValue,
            BranchCode = "UNKNOWN",
            BranchName = "Unknown Hostel Branch"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Hostel not found.", await response.Content.ReadAsStringAsync());
        await AssertBranchNotCreatedAsync("UNKNOWN");
    }

    [Fact]
    public async Task Branch_create_with_another_tenants_hostel_is_indistinguishable_from_unknown()
    {
        await _fixture.ResetAndSeedAsync();
        var foreignHostelId = await AddHostelAsync(
            _fixture.Data.TenantB.TenantId,
            "Tenant B Hostel");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var foreign = await client.PostAsJsonAsync("/api/Branch", new
        {
            HostelId = foreignHostelId,
            BranchCode = "CROSS",
            BranchName = "Cross Tenant Branch"
        });
        var unknown = await client.PostAsJsonAsync("/api/Branch", new
        {
            HostelId = long.MaxValue,
            BranchCode = "CROSS",
            BranchName = "Cross Tenant Branch"
        });

        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(
            WithoutTraceId(await unknown.Content.ReadAsStringAsync()),
            WithoutTraceId(await foreign.Content.ReadAsStringAsync()));
        await AssertBranchNotCreatedAsync("CROSS");
    }

    [Fact]
    public async Task Branch_create_under_an_inactive_hostel_is_rejected()
    {
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(
            _fixture.Data.TenantA.TenantId,
            "Inactive Hostel",
            isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Branch", new
        {
            HostelId = hostelId,
            BranchCode = "INACTIVE",
            BranchName = "Inactive Hostel Branch"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("Hostel is inactive.", await response.Content.ReadAsStringAsync());
        await AssertBranchNotCreatedAsync("INACTIVE");
    }

    [Fact]
    public async Task Main_branch_manual_deactivation_requires_another_active_branch_in_same_hostel()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Main Branch Guard Hostel");
        var mainBranchId = await AddBranchAsync(
            tenantId,
            hostelId,
            "MAIN-GUARD",
            isActive: true,
            isMainBranch: true);
        await AddBranchAsync(
            tenantId,
            hostelId,
            "INACTIVE-SIBLING",
            isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync(
            $"/api/Branch/{mainBranchId}/deactivate",
            null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(
            "another active branch exists in the same hostel",
            await response.Content.ReadAsStringAsync());
        await using var context = _fixture.CreateDbContext();
        Assert.True((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(branch => branch.BranchId == mainBranchId)).IsActive);
        Assert.Equal(0, await CountAuditsAsync());
    }

    [Fact]
    public async Task Main_branch_manual_deactivation_succeeds_when_same_hostel_has_another_active_branch()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Main Branch Allowed Hostel");
        var mainBranchId = await AddBranchAsync(
            tenantId,
            hostelId,
            "MAIN-ALLOWED",
            isActive: true,
            isMainBranch: true);
        var siblingBranchId = await AddBranchAsync(
            tenantId,
            hostelId,
            "ACTIVE-SIBLING",
            isActive: true);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync(
            $"/api/Branch/{mainBranchId}/deactivate",
            null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.False((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(branch => branch.BranchId == mainBranchId)).IsActive);
        Assert.True((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(branch => branch.BranchId == siblingBranchId)).IsActive);
        var audit = await context.AuditLogs.IgnoreQueryFilters()
            .SingleAsync(entry => entry.EntityName == "Branch" &&
                                  entry.EntityId == mainBranchId);
        Assert.Equal("Deactivate", audit.ActionName);
        Assert.Equal(tenantId, audit.TenantId);
    }

    [Fact]
    public async Task Active_branch_in_another_hostel_does_not_allow_main_branch_deactivation()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Main Branch Isolated Hostel");
        var otherHostelId = await AddHostelAsync(tenantId, "Other Active Hostel");
        var mainBranchId = await AddBranchAsync(
            tenantId,
            hostelId,
            "MAIN-ISOLATED",
            isActive: true,
            isMainBranch: true);
        await AddBranchAsync(
            tenantId,
            otherHostelId,
            "OTHER-HOSTEL-ACTIVE",
            isActive: true);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync(
            $"/api/Branch/{mainBranchId}/deactivate",
            null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.True((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(branch => branch.BranchId == mainBranchId)).IsActive);
        Assert.Equal(0, await CountAuditsAsync());
    }

    [Fact]
    public async Task Non_main_branch_can_be_deactivated_without_another_active_branch()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Non-main Deactivation Hostel");
        var branchId = await AddBranchAsync(
            tenantId,
            hostelId,
            "NON-MAIN",
            isActive: true);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync(
            $"/api/Branch/{branchId}/deactivate",
            null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.False((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(branch => branch.BranchId == branchId)).IsActive);
        Assert.Equal(1, await CountAuditsAsync());
    }

    [Fact]
    public async Task Repeated_manual_deactivation_of_inactive_main_branch_is_a_no_op()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Inactive Main Branch Hostel");
        var mainBranchId = await AddBranchAsync(
            tenantId,
            hostelId,
            "INACTIVE-MAIN",
            isActive: false,
            isMainBranch: true);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync(
            $"/api/Branch/{mainBranchId}/deactivate",
            null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, await CountAuditsAsync());
    }

    [Fact]
    public async Task Branch_deactivation_does_not_disclose_or_change_another_tenants_branch()
    {
        await _fixture.ResetAndSeedAsync();
        var foreignHostelId = await AddHostelAsync(
            _fixture.Data.TenantB.TenantId,
            "Foreign Branch Deactivation Hostel");
        var foreignBranchId = await AddBranchAsync(
            _fixture.Data.TenantB.TenantId,
            foreignHostelId,
            "FOREIGN",
            isActive: true);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var foreign = await client.PatchAsync(
            $"/api/Branch/{foreignBranchId}/deactivate",
            null);
        var missing = await client.PatchAsync(
            $"/api/Branch/{long.MaxValue}/deactivate",
            null);

        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(
            WithoutTraceId(await missing.Content.ReadAsStringAsync()),
            WithoutTraceId(await foreign.Content.ReadAsStringAsync()));
        await using var context = _fixture.CreateDbContext();
        Assert.True((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(branch => branch.BranchId == foreignBranchId)).IsActive);
        Assert.Equal(0, await CountAuditsAsync());
    }

    [Fact]
    public async Task Hostel_deactivate_cascades_to_active_child_branches_only_and_audits_each()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Cascade Hostel");
        var otherHostelId = await AddHostelAsync(tenantId, "Untouched Hostel");
        var active1 = await AddBranchAsync(tenantId, hostelId, "C1", true);
        var active2 = await AddBranchAsync(tenantId, hostelId, "C2", true);
        var alreadyInactive = await AddBranchAsync(tenantId, hostelId, "C3", false);
        var otherHostelBranch = await AddBranchAsync(tenantId, otherHostelId, "O1", true);
        var unlinked = _fixture.Data.StudentA.BranchId;
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PatchAsync($"/api/Hostel/{hostelId}/deactivate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.False((await context.Hostels.IgnoreQueryFilters()
            .SingleAsync(x => x.HostelId == hostelId)).IsActive);
        Assert.True((await context.Hostels.IgnoreQueryFilters()
            .SingleAsync(x => x.HostelId == otherHostelId)).IsActive);
        var states = await context.Branches.IgnoreQueryFilters()
            .Where(x => new[] { active1, active2, alreadyInactive, otherHostelBranch, unlinked }
                .Contains(x.BranchId))
            .ToDictionaryAsync(x => x.BranchId, x => x.IsActive);
        Assert.False(states[active1]);
        Assert.False(states[active2]);
        Assert.False(states[alreadyInactive]);
        Assert.True(states[otherHostelBranch]);
        Assert.True(states[unlinked]);

        var audits = await context.AuditLogs.IgnoreQueryFilters()
            .Where(x => x.ActionName == "Deactivate")
            .OrderBy(x => x.AuditLogId)
            .Select(x => new { x.EntityName, x.EntityId, x.TenantId })
            .ToListAsync();
        Assert.Equal(
            new[]
            {
                new { EntityName = "Branch", EntityId = active1, TenantId = tenantId },
                new { EntityName = "Branch", EntityId = active2, TenantId = tenantId },
                new { EntityName = "Hostel", EntityId = hostelId, TenantId = tenantId }
            },
            audits);
    }

    [Fact]
    public async Task Repeated_hostel_deactivate_changes_nothing_and_adds_no_audit()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Repeat Hostel");
        var mainBranchId = await AddBranchAsync(
            tenantId,
            hostelId,
            "R1",
            isActive: true,
            isMainBranch: true);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/deactivate", null)).StatusCode);
        var auditsAfterFirst = await CountAuditsAsync();
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/deactivate", null)).StatusCode);

        Assert.Equal(2, auditsAfterFirst);
        Assert.Equal(auditsAfterFirst, await CountAuditsAsync());
        await using var context = _fixture.CreateDbContext();
        Assert.False((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(branch => branch.BranchId == mainBranchId)).IsActive);
    }

    [Fact]
    public async Task Hostel_deactivate_preserves_students_rooms_beds_and_allocations()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var branchId = _fixture.Data.StudentA.BranchId;
        var hostelId = await AddHostelAsync(tenantId, "History Hostel");
        await using (var link = _fixture.CreateDbContext())
        {
            await link.Branches.IgnoreQueryFilters()
                .Where(x => x.BranchId == branchId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.HostelId, hostelId));
        }

        var before = await SnapshotHistoryAsync(tenantId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/deactivate", null)).StatusCode);

        await using var context = _fixture.CreateDbContext();
        Assert.False((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == branchId)).IsActive);
        Assert.Equal(before, await SnapshotHistoryAsync(tenantId));
    }

    [Fact]
    public async Task Hostel_deactivate_cannot_reach_another_tenants_branches()
    {
        await _fixture.ResetAndSeedAsync();
        var hostelB = await AddHostelAsync(_fixture.Data.TenantB.TenantId, "Tenant B Cascade");
        var branchB = await AddBranchAsync(_fixture.Data.TenantB.TenantId, hostelB, "B9", true);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PatchAsync($"/api/Hostel/{hostelB}/deactivate", null)).StatusCode);

        await using var context = _fixture.CreateDbContext();
        Assert.True((await context.Hostels.IgnoreQueryFilters()
            .SingleAsync(x => x.HostelId == hostelB)).IsActive);
        Assert.True((await context.Branches.IgnoreQueryFilters()
            .SingleAsync(x => x.BranchId == branchB)).IsActive);
        Assert.Equal(0, await CountAuditsAsync());
    }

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
        return string.Join("|", students.Concat(rooms).Concat(beds).Concat(allocations));
    }

    private static string WithoutTraceId(string body) =>
        System.Text.RegularExpressions.Regex.Replace(body, "\"TraceId\":\"[^\"]*\"", "");

    private async Task<int> CountAuditsAsync()
    {
        await using var context = _fixture.CreateDbContext();
        return await context.AuditLogs.IgnoreQueryFilters()
            .CountAsync(x => x.ActionName == "Deactivate");
    }

    private async Task AssertBranchNotCreatedAsync(string branchCode)
    {
        await using var context = _fixture.CreateDbContext();
        Assert.False(await context.Branches.IgnoreQueryFilters()
            .AnyAsync(x => x.BranchCode == branchCode));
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
        long hostelId,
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
