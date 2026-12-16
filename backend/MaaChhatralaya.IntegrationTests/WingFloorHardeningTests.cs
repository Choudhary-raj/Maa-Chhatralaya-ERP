using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Rooms;
using MaaChhatralaya.Application.Services;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Wing/Floor Commit 7: branch lifecycle protection (branch deactivation is blocked
/// while active Wings or Floors exist; hostel deactivation likewise, approved
/// 2026-12-16), concurrency hardening across Hostel, Branch, Wing,
/// Floor and Room floor assignment, and tenant isolation down to the database
/// constraints. Disposable Testcontainers database only.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class WingFloorHardeningTests
{
    private const string StructureBlockMessage = "Branch cannot be deactivated while it has active wings";

    private const string HostelBlockMessage = "Hostel cannot be deactivated while its branches have active wings";

    private readonly PostgresFixture _fixture;

    public WingFloorHardeningTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private long TenantA => _fixture.Data.TenantA.TenantId;

    private long TenantB => _fixture.Data.TenantB.TenantId;

    private long BranchA => _fixture.Data.StudentA.BranchId;

    private long BranchB => _fixture.Data.StudentB.BranchId;

    private long ActorA => _fixture.Data.Users["admin-a"].UserId;

    private long ActorB => _fixture.Data.Users["superadmin-b"].UserId;

    // ================================================== Branch lifecycle protection

    [Fact]
    public async Task Branch_deactivation_is_blocked_by_an_active_wing_only()
    {
        await _fixture.ResetAndSeedAsync();
        await Wings(w => w.CreateAsync(BranchA, "Empty Wing", null));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Branches(b => b.DeactivateAsync(BranchA)));

        Assert.Equal(
            "Branch cannot be deactivated while it has active wings (1) or floors (0).",
            error.Message);
        await AssertBranchActiveAsync(BranchA, true);
        Assert.Equal(0, await CountBranchDeactivateAuditsAsync(BranchA));
    }

    [Fact]
    public async Task Branch_deactivation_is_blocked_by_an_active_floor_without_a_wing()
    {
        await _fixture.ResetAndSeedAsync();
        await Floors(f => f.CreateAsync(BranchA, null, 0, "Ground"));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Branches(b => b.DeactivateAsync(BranchA)));

        Assert.Equal(
            "Branch cannot be deactivated while it has active wings (0) or floors (1).",
            error.Message);
        await AssertBranchActiveAsync(BranchA, true);
        Assert.Equal(0, await CountBranchDeactivateAuditsAsync(BranchA));
    }

    [Fact]
    public async Task Branch_deactivation_is_blocked_by_active_wings_and_floors_and_reports_counts()
    {
        await _fixture.ResetAndSeedAsync();
        var wing = await Wings(w => w.CreateAsync(BranchA, "North", null));
        await Floors(f => f.CreateAsync(BranchA, wing.WingId, 1, "N1"));
        await Floors(f => f.CreateAsync(BranchA, null, 1, "Main 1"));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Branches(b => b.DeactivateAsync(BranchA)));

        Assert.Equal(
            "Branch cannot be deactivated while it has active wings (1) or floors (2).",
            error.Message);
        await AssertBranchActiveAsync(BranchA, true);
    }

    [Fact]
    public async Task Branch_deactivation_is_allowed_once_wings_and_floors_are_inactive()
    {
        await _fixture.ResetAndSeedAsync();
        var wing = await Wings(w => w.CreateAsync(BranchA, "North", null));
        var inWing = await Floors(f => f.CreateAsync(BranchA, wing.WingId, 1, "N1"));
        var noWing = await Floors(f => f.CreateAsync(BranchA, null, 1, "Main 1"));

        // Child-first order, as the D2 rule requires.
        await Floors(f => f.DeactivateAsync(inWing.FloorId));
        await Assert.ThrowsAsync<BusinessRuleException>(() => Branches(b => b.DeactivateAsync(BranchA)));
        await Wings(w => w.DeactivateAsync(wing.WingId));
        await Assert.ThrowsAsync<BusinessRuleException>(() => Branches(b => b.DeactivateAsync(BranchA)));
        await Floors(f => f.DeactivateAsync(noWing.FloorId));

        // Inactive wings and floors do not block.
        await Branches(b => b.DeactivateAsync(BranchA));

        await AssertBranchActiveAsync(BranchA, false);
        Assert.Equal(1, await CountBranchDeactivateAuditsAsync(BranchA));
    }

    [Fact]
    public async Task Branch_without_structure_deactivates_as_before_and_repeat_is_a_no_op()
    {
        await _fixture.ResetAndSeedAsync();

        await Branches(b => b.DeactivateAsync(BranchA));
        await Branches(b => b.DeactivateAsync(BranchA));

        await AssertBranchActiveAsync(BranchA, false);
        Assert.Equal(1, await CountBranchDeactivateAuditsAsync(BranchA));
    }

    [Fact]
    public async Task Re_deactivating_an_inactive_branch_stays_a_no_op_even_with_active_structure()
    {
        // Such a state can exist only from earlier data (for example a hostel cascade);
        // the idempotent no-op path is unchanged and checks nothing.
        await _fixture.ResetAndSeedAsync();
        await Wings(w => w.CreateAsync(BranchA, "Legacy", null));
        await SetBranchActiveAsync(BranchA, false);

        await Branches(b => b.DeactivateAsync(BranchA));

        await AssertBranchActiveAsync(BranchA, false);
        Assert.Equal(0, await CountBranchDeactivateAuditsAsync(BranchA));
    }

    [Fact]
    public async Task Reactivating_a_wing_or_floor_under_an_inactive_branch_is_still_rejected()
    {
        await _fixture.ResetAndSeedAsync();
        var wing = await Wings(w => w.CreateAsync(BranchA, "North", null));
        var floor = await Floors(f => f.CreateAsync(BranchA, null, 1, "Main 1"));
        await Floors(f => f.DeactivateAsync(floor.FloorId));
        await Wings(w => w.DeactivateAsync(wing.WingId));
        await Branches(b => b.DeactivateAsync(BranchA));

        var wingError = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Wings(w => w.ReactivateAsync(wing.WingId)));
        var floorError = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Floors(f => f.ReactivateAsync(floor.FloorId)));

        Assert.Equal("Branch is inactive.", wingError.Message);
        Assert.Equal("Branch is inactive.", floorError.Message);
        await using var verify = _fixture.CreateDbContext();
        Assert.False((await verify.Wings.AsNoTracking().SingleAsync(x => x.WingId == wing.WingId)).IsActive);
        Assert.False((await verify.Floors.AsNoTracking().SingleAsync(x => x.FloorId == floor.FloorId)).IsActive);
    }

    [Fact]
    public async Task Main_branch_rules_are_unchanged_and_combine_with_the_structure_rule()
    {
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(TenantA, "Structure Main Hostel");
        var mainBranch = await AddBranchAsync(TenantA, hostelId, "SM-MAIN", isActive: true, isMainBranch: true);
        await Wings(w => w.CreateAsync(mainBranch, "Main Wing", null));

        // Without another active branch the existing Main Branch guard answers first.
        var mainGuard = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Branches(b => b.DeactivateAsync(mainBranch)));
        Assert.Contains("another active branch exists in the same hostel", mainGuard.Message);

        // With an active sibling the Main Branch guard passes; the structure rule blocks.
        await AddBranchAsync(TenantA, hostelId, "SM-SIBLING", isActive: true);
        var structure = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Branches(b => b.DeactivateAsync(mainBranch)));
        Assert.StartsWith(StructureBlockMessage, structure.Message);
        await AssertBranchActiveAsync(mainBranch, true);

        var wingId = (await Wings(w => w.ListByBranchAsync(mainBranch))).Single().WingId;
        await Wings(w => w.DeactivateAsync(wingId));
        await Branches(b => b.DeactivateAsync(mainBranch));
        await AssertBranchActiveAsync(mainBranch, false);
    }

    [Fact]
    public async Task Another_tenants_active_structure_never_blocks_or_unblocks_a_branch()
    {
        await _fixture.ResetAndSeedAsync();
        await Wings(w => w.CreateAsync(BranchB, "B Wing", null), TenantB);
        await Floors(f => f.CreateAsync(BranchB, null, 1, "B1"), TenantB);

        // Tenant A cannot touch tenant B's branch at all.
        await Assert.ThrowsAsync<NotFoundException>(() => Branches(b => b.DeactivateAsync(BranchB)));
        // Tenant B's structure does not count for tenant A's branch.
        await Branches(b => b.DeactivateAsync(BranchA));
        // And it still blocks tenant B's own branch.
        var error = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Branches(b => b.DeactivateAsync(BranchB), TenantB));
        Assert.Equal(
            "Branch cannot be deactivated while it has active wings (1) or floors (1).",
            error.Message);

        await AssertBranchActiveAsync(BranchA, false);
        await AssertBranchActiveAsync(BranchB, true);
    }

    [Fact]
    public async Task Branch_deactivate_api_returns_409_while_structure_is_active_and_200_after()
    {
        await _fixture.ResetAndSeedAsync();
        var wing = await Wings(w => w.CreateAsync(BranchA, "Api Wing", null));
        var floor = await Floors(f => f.CreateAsync(BranchA, wing.WingId, 1, "Api 1"));
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        var blocked = await client.PatchAsync($"/api/Branch/{BranchA}/deactivate", null);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        var body = await blocked.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(body);
        Assert.False(body.Success);
        Assert.Equal("BUSINESS_RULE", body.ErrorCode);
        Assert.Equal(
            "Branch cannot be deactivated while it has active wings (1) or floors (1).",
            body.Message);
        await AssertBranchActiveAsync(BranchA, true);

        await Floors(f => f.DeactivateAsync(floor.FloorId));
        await Wings(w => w.DeactivateAsync(wing.WingId));

        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Branch/{BranchA}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Branch/{BranchA}/deactivate", null)).StatusCode);
        await AssertBranchActiveAsync(BranchA, false);
        Assert.Equal(1, await CountBranchDeactivateAuditsAsync(BranchA));
    }

    [Fact]
    public async Task Jwt_tenant_switching_keeps_branch_protection_per_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        await Wings(w => w.CreateAsync(BranchB, "B Wing", null), TenantB);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var clientA = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        using var clientB = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-b"]);

        Assert.Equal(HttpStatusCode.NotFound,
            (await clientA.PatchAsync($"/api/Branch/{BranchB}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await clientB.PatchAsync($"/api/Branch/{BranchB}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await clientA.PatchAsync($"/api/Branch/{BranchA}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientB.PatchAsync($"/api/Branch/{BranchA}/reactivate", null)).StatusCode);

        await AssertBranchActiveAsync(BranchA, false);
        await AssertBranchActiveAsync(BranchB, true);
    }

    // ============================================ Hostel deactivation protection
    // Approved 2026-12-16 ("A: Block hostel deactivation"): active Wings or Floors
    // under any branch of the hostel block the hostel deactivation with 409. Without
    // active structure the 2026-12-14 cascade is unchanged.

    [Fact]
    public async Task Hostel_deactivation_is_blocked_when_a_branch_has_active_structure()
    {
        // Flipped from the earlier pending-decision test that pinned the cascade.
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(TenantA, "Cascade Structure Hostel");
        var mainBranch = await AddBranchAsync(TenantA, hostelId, "CS-MAIN", isActive: true, isMainBranch: true);
        var branchId = await AddBranchAsync(TenantA, hostelId, "CS-BR", isActive: true);
        var wing = await Wings(w => w.CreateAsync(branchId, "Cascade Wing", null));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Hostels(h => h.DeactivateAsync(new Hostel { HostelId = hostelId })));

        Assert.Equal(
            "Hostel cannot be deactivated while its branches have active wings (1) or floors (0).",
            error.Message);
        await AssertHostelUnchangedAsync(hostelId, mainBranch, branchId);
        await using var verify = _fixture.CreateDbContext();
        Assert.True((await verify.Wings.AsNoTracking().SingleAsync(x => x.WingId == wing.WingId)).IsActive);
    }

    [Fact]
    public async Task Hostel_deactivation_is_blocked_by_an_active_floor_without_a_wing()
    {
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(TenantA, "Floor Only Hostel");
        var mainBranch = await AddBranchAsync(TenantA, hostelId, "FO-MAIN", isActive: true, isMainBranch: true);
        var branchId = await AddBranchAsync(TenantA, hostelId, "FO-BR", isActive: true);
        await Floors(f => f.CreateAsync(branchId, null, 0, "Ground"));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Hostels(h => h.DeactivateAsync(new Hostel { HostelId = hostelId })));

        Assert.Equal(
            "Hostel cannot be deactivated while its branches have active wings (0) or floors (1).",
            error.Message);
        await AssertHostelUnchangedAsync(hostelId, mainBranch, branchId);
    }

    [Fact]
    public async Task Hostel_deactivation_is_blocked_by_structure_in_the_main_branch_and_sums_all_branches()
    {
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(TenantA, "Main Structure Hostel");
        var mainBranch = await AddBranchAsync(TenantA, hostelId, "MS-MAIN", isActive: true, isMainBranch: true);
        var branchId = await AddBranchAsync(TenantA, hostelId, "MS-BR", isActive: true);
        var mainWing = await Wings(w => w.CreateAsync(mainBranch, "Main Wing", null));
        await Floors(f => f.CreateAsync(mainBranch, mainWing.WingId, 1, "MW1"));
        await Floors(f => f.CreateAsync(mainBranch, null, 1, "M1"));
        await Wings(w => w.CreateAsync(branchId, "Other Wing", null));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Hostels(h => h.DeactivateAsync(new Hostel { HostelId = hostelId })));

        Assert.Equal(
            "Hostel cannot be deactivated while its branches have active wings (2) or floors (2).",
            error.Message);
        await AssertHostelUnchangedAsync(hostelId, mainBranch, branchId);
    }

    [Fact]
    public async Task Hostel_deactivation_is_allowed_after_structure_is_deactivated_and_cascades_as_before()
    {
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(TenantA, "Cleanup Hostel");
        var mainBranch = await AddBranchAsync(TenantA, hostelId, "CU-MAIN", isActive: true, isMainBranch: true);
        var branchId = await AddBranchAsync(TenantA, hostelId, "CU-BR", isActive: true);
        var wing = await Wings(w => w.CreateAsync(mainBranch, "Main Wing", null));
        var floor = await Floors(f => f.CreateAsync(branchId, null, 1, "B1"));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => Hostels(h => h.DeactivateAsync(new Hostel { HostelId = hostelId })));
        await Floors(f => f.DeactivateAsync(floor.FloorId));
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => Hostels(h => h.DeactivateAsync(new Hostel { HostelId = hostelId })));
        await Wings(w => w.DeactivateAsync(wing.WingId));

        await Hostels(h => h.DeactivateAsync(new Hostel { HostelId = hostelId }));
        // Repeat is an idempotent no-op.
        await Hostels(h => h.DeactivateAsync(new Hostel { HostelId = hostelId }));

        await AssertHostelActiveAsync(hostelId, false);
        // The cascade deactivates the Main Branch too, as approved on 2026-12-14.
        await AssertBranchActiveAsync(mainBranch, false);
        await AssertBranchActiveAsync(branchId, false);
        Assert.Equal(1, await CountHostelDeactivateAuditsAsync(hostelId));
        Assert.Equal(1, await CountBranchDeactivateAuditsAsync(mainBranch));
        Assert.Equal(1, await CountBranchDeactivateAuditsAsync(branchId));
    }

    [Fact]
    public async Task Hostel_with_only_inactive_structure_or_none_deactivates_as_before()
    {
        await _fixture.ResetAndSeedAsync();
        var inactiveHostel = await AddHostelAsync(TenantA, "Inactive Structure Hostel");
        var inactiveMain = await AddBranchAsync(TenantA, inactiveHostel, "IS-MAIN", isActive: true, isMainBranch: true);
        var wing = await Wings(w => w.CreateAsync(inactiveMain, "Old Wing", null));
        var floor = await Floors(f => f.CreateAsync(inactiveMain, wing.WingId, 1, "Old 1"));
        await Floors(f => f.DeactivateAsync(floor.FloorId));
        await Wings(w => w.DeactivateAsync(wing.WingId));
        var emptyHostel = await AddHostelAsync(TenantA, "Empty Structure Hostel");
        var emptyMain = await AddBranchAsync(TenantA, emptyHostel, "ES-MAIN", isActive: true, isMainBranch: true);

        await Hostels(h => h.DeactivateAsync(new Hostel { HostelId = inactiveHostel }));
        await Hostels(h => h.DeactivateAsync(new Hostel { HostelId = emptyHostel }));

        await AssertHostelActiveAsync(inactiveHostel, false);
        await AssertBranchActiveAsync(inactiveMain, false);
        await AssertHostelActiveAsync(emptyHostel, false);
        await AssertBranchActiveAsync(emptyMain, false);
    }

    [Fact]
    public async Task Hostel_deactivation_ignores_structure_of_other_hostels_and_other_tenants()
    {
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(TenantA, "Isolated Hostel");
        var mainBranch = await AddBranchAsync(TenantA, hostelId, "IH-MAIN", isActive: true, isMainBranch: true);
        var otherHostel = await AddHostelAsync(TenantA, "Neighbour Hostel");
        var otherHostelBranch = await AddBranchAsync(TenantA, otherHostel, "NH-MAIN", isActive: true, isMainBranch: true);
        await Wings(w => w.CreateAsync(otherHostelBranch, "Neighbour Wing", null));
        await Floors(f => f.CreateAsync(otherHostelBranch, null, 1, "N1"));
        // A branch outside this hostel in the same tenant, and tenant B's structure.
        await Wings(w => w.CreateAsync(BranchA, "Unlinked Wing", null));
        await Wings(w => w.CreateAsync(BranchB, "B Wing", null), TenantB);
        await Floors(f => f.CreateAsync(BranchB, null, 1, "B1"), TenantB);

        await Hostels(h => h.DeactivateAsync(new Hostel { HostelId = hostelId }));

        await AssertHostelActiveAsync(hostelId, false);
        await AssertBranchActiveAsync(mainBranch, false);
        // Nothing outside the hostel changed.
        await AssertHostelActiveAsync(otherHostel, true);
        await AssertBranchActiveAsync(otherHostelBranch, true);
        await AssertBranchActiveAsync(BranchA, true);
        await AssertBranchActiveAsync(BranchB, true);
        // And another hostel's structure still blocks that hostel.
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => Hostels(h => h.DeactivateAsync(new Hostel { HostelId = otherHostel })));
    }

    [Fact]
    public async Task Hostel_deactivate_api_returns_409_while_structure_is_active_and_200_after()
    {
        await _fixture.ResetAndSeedAsync();
        var hostelId = await AddHostelAsync(TenantA, "Api Hostel");
        var mainBranch = await AddBranchAsync(TenantA, hostelId, "AH-MAIN", isActive: true, isMainBranch: true);
        var wing = await Wings(w => w.CreateAsync(mainBranch, "Api Wing", null));
        var floor = await Floors(f => f.CreateAsync(mainBranch, wing.WingId, 1, "Api 1"));
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        var blocked = await client.PatchAsync($"/api/Hostel/{hostelId}/deactivate", null);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        var body = await blocked.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(body);
        Assert.False(body.Success);
        Assert.Equal("BUSINESS_RULE", body.ErrorCode);
        Assert.Equal(
            "Hostel cannot be deactivated while its branches have active wings (1) or floors (1).",
            body.Message);
        await AssertHostelActiveAsync(hostelId, true);
        await AssertBranchActiveAsync(mainBranch, true);
        Assert.Equal(0, await CountHostelDeactivateAuditsAsync(hostelId));

        await Floors(f => f.DeactivateAsync(floor.FloorId));
        await Wings(w => w.DeactivateAsync(wing.WingId));

        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/deactivate", null)).StatusCode);
        await AssertHostelActiveAsync(hostelId, false);
        await AssertBranchActiveAsync(mainBranch, false);
        Assert.Equal(1, await CountHostelDeactivateAuditsAsync(hostelId));
    }

    // ======================================================== Concurrency hardening

    [Fact]
    public async Task Branch_deactivate_racing_wing_create_leaves_no_active_wing_under_an_inactive_branch()
    {
        for (var round = 0; round < 4; round++)
        {
            await _fixture.ResetAndSeedAsync();

            var outcomes = await RunContendedAsync(
                BranchLock(BranchA),
                () => Wings(w => w.CreateAsync(BranchA, "Race", null)),
                () => Branches(b => b.DeactivateAsync(BranchA)));

            Assert.Equal(1, outcomes.Count(e => e is null));
            await AssertNoActiveStructureUnderInactiveBranchAsync(BranchA);
        }
    }

    [Fact]
    public async Task Branch_deactivate_racing_floor_create_leaves_no_active_floor_under_an_inactive_branch()
    {
        for (var round = 0; round < 4; round++)
        {
            await _fixture.ResetAndSeedAsync();

            var outcomes = await RunContendedAsync(
                BranchLock(BranchA),
                () => Floors(f => f.CreateAsync(BranchA, null, 1, "Race")),
                () => Branches(b => b.DeactivateAsync(BranchA)));

            Assert.Equal(1, outcomes.Count(e => e is null));
            await AssertNoActiveStructureUnderInactiveBranchAsync(BranchA);
        }
    }

    [Fact]
    public async Task Branch_deactivate_racing_wing_and_floor_reactivate_stays_consistent()
    {
        for (var round = 0; round < 4; round++)
        {
            await _fixture.ResetAndSeedAsync();
            var wing = await Wings(w => w.CreateAsync(BranchA, "Race", null));
            var floor = await Floors(f => f.CreateAsync(BranchA, null, 1, "Race"));
            await Wings(w => w.DeactivateAsync(wing.WingId));
            await Floors(f => f.DeactivateAsync(floor.FloorId));

            var outcomes = await RunContendedAsync(
                BranchLock(BranchA),
                () => Wings(w => w.ReactivateAsync(wing.WingId)),
                () => Floors(f => f.ReactivateAsync(floor.FloorId)),
                () => Branches(b => b.DeactivateAsync(BranchA)));

            await AssertNoActiveStructureUnderInactiveBranchAsync(BranchA);
            await using var verify = _fixture.CreateDbContext();
            var branchActive = (await verify.Branches.AsNoTracking().SingleAsync(x => x.BranchId == BranchA)).IsActive;
            // Either the branch won (both reactivations rejected) or it was blocked.
            Assert.Equal(branchActive ? 2 : 1, outcomes.Count(e => e is null));
        }
    }

    [Fact]
    public async Task Hostel_cascade_racing_wing_create_completes_without_deadlock()
    {
        for (var round = 0; round < 3; round++)
        {
            await _fixture.ResetAndSeedAsync();
            var hostelId = await AddHostelAsync(TenantA, $"Cascade Race {round}");
            var branchId = await AddBranchAsync(TenantA, hostelId, $"CR-{round}", isActive: true);

            var outcomes = await RunContendedAsync(
                BranchLock(branchId),
                () => Wings(w => w.CreateAsync(branchId, "Race", null)),
                () => Hostels(h => h.DeactivateAsync(new Hostel { HostelId = hostelId })));

            // Exactly one wins: either the wing commits first and the hostel
            // deactivation is blocked by it, or the cascade wins and the wing create
            // is rejected because the branch is inactive.
            Assert.Equal(1, outcomes.Count(e => e is null));
            await AssertHostelRaceOutcomeAsync(hostelId, branchId, outcomes[0] is null, outcomes[1]);
        }
    }

    [Fact]
    public async Task Hostel_deactivate_racing_floor_create_stays_consistent()
    {
        for (var round = 0; round < 3; round++)
        {
            await _fixture.ResetAndSeedAsync();
            var hostelId = await AddHostelAsync(TenantA, $"Floor Race {round}");
            var mainBranch = await AddBranchAsync(TenantA, hostelId, $"FR-M-{round}", isActive: true, isMainBranch: true);
            var branchId = await AddBranchAsync(TenantA, hostelId, $"FR-{round}", isActive: true);

            var outcomes = await RunContendedAsync(
                BranchLock(branchId),
                () => Floors(f => f.CreateAsync(branchId, null, 1, "Race")),
                () => Hostels(h => h.DeactivateAsync(new Hostel { HostelId = hostelId })));

            Assert.Equal(1, outcomes.Count(e => e is null));
            await AssertHostelRaceOutcomeAsync(hostelId, branchId, outcomes[0] is null, outcomes[1]);
            await AssertNoActiveStructureUnderInactiveBranchAsync(mainBranch);
        }
    }

    [Fact]
    public async Task Hostel_deactivate_racing_wing_and_floor_creates_on_two_branches_has_no_deadlock()
    {
        for (var round = 0; round < 3; round++)
        {
            await _fixture.ResetAndSeedAsync();
            var hostelId = await AddHostelAsync(TenantA, $"Two Branch Race {round}");
            var mainBranch = await AddBranchAsync(TenantA, hostelId, $"TB-M-{round}", isActive: true, isMainBranch: true);
            var otherBranch = await AddBranchAsync(TenantA, hostelId, $"TB-O-{round}", isActive: true);

            // Hold the higher branch so the hostel deactivation queues behind it while
            // already holding the hostel row and the lower branch.
            var outcomes = await RunContendedAsync(
                BranchLock(otherBranch),
                () => Wings(w => w.CreateAsync(otherBranch, "Race", null)),
                () => Floors(f => f.CreateAsync(mainBranch, null, 1, "Race")),
                () => Hostels(h => h.DeactivateAsync(new Hostel { HostelId = hostelId })));

            await AssertNoActiveStructureUnderInactiveBranchAsync(mainBranch);
            await AssertNoActiveStructureUnderInactiveBranchAsync(otherBranch);
            await using var verify = _fixture.CreateDbContext();
            var hostelActive = (await verify.Hostels.IgnoreQueryFilters().AsNoTracking()
                .SingleAsync(x => x.HostelId == hostelId)).IsActive;
            if (hostelActive)
            {
                Assert.StartsWith(HostelBlockMessage, outcomes[2]!.Message);
            }
            else
            {
                Assert.Null(outcomes[2]);
                Assert.All(outcomes.Take(2), e => Assert.Equal("Branch is inactive.", e!.Message));
            }
        }
    }

    [Fact]
    public async Task Parallel_wing_creates_with_the_same_name_create_exactly_one_wing()
    {
        await _fixture.ResetAndSeedAsync();

        var outcomes = await RunContendedAsync(
            BranchLock(BranchA),
            Enumerable.Range(0, 5)
                .Select(i => (Func<Task>)(() => Wings(w => w.CreateAsync(BranchA, i % 2 == 0 ? "Twin Wing" : "  twin   WING ", null))))
                .ToArray());

        Assert.Equal(1, outcomes.Count(e => e is null));
        Assert.All(outcomes.Where(e => e is not null),
            e => Assert.Equal(StructureDuplicates.WingNameMessage, e!.Message));
        await using var verify = _fixture.CreateDbContext();
        Assert.Equal(1, await verify.Wings.CountAsync(x => x.BranchId == BranchA));
    }

    [Fact]
    public async Task Parallel_floor_creates_with_the_same_number_create_exactly_one_floor_per_scope()
    {
        await _fixture.ResetAndSeedAsync();
        var wing = await Wings(w => w.CreateAsync(BranchA, "Scope", null));

        var noWing = await RunContendedAsync(
            BranchLock(BranchA),
            Enumerable.Range(0, 4)
                .Select(i => (Func<Task>)(() => Floors(f => f.CreateAsync(BranchA, null, 3, $"No wing {i}"))))
                .ToArray());
        var inWing = await RunContendedAsync(
            BranchLock(BranchA),
            Enumerable.Range(0, 4)
                .Select(i => (Func<Task>)(() => Floors(f => f.CreateAsync(BranchA, wing.WingId, 3, $"In wing {i}"))))
                .ToArray());

        Assert.Equal(1, noWing.Count(e => e is null));
        Assert.Equal(1, inWing.Count(e => e is null));
        await using var verify = _fixture.CreateDbContext();
        Assert.Equal(1, await verify.Floors.CountAsync(x => x.BranchId == BranchA && x.WingId == null && x.FloorNumber == 3));
        Assert.Equal(1, await verify.Floors.CountAsync(x => x.WingId == wing.WingId && x.FloorNumber == 3));
    }

    [Fact]
    public async Task Wing_deactivate_racing_floor_create_under_it_stays_consistent()
    {
        for (var round = 0; round < 4; round++)
        {
            await _fixture.ResetAndSeedAsync();
            var wing = await Wings(w => w.CreateAsync(BranchA, "Race", null));

            var outcomes = await RunContendedAsync(
                BranchLock(BranchA),
                () => Floors(f => f.CreateAsync(BranchA, wing.WingId, 1, "Race")),
                () => Wings(w => w.DeactivateAsync(wing.WingId)));

            Assert.Equal(1, outcomes.Count(e => e is null));
            await using var verify = _fixture.CreateDbContext();
            var wingActive = (await verify.Wings.AsNoTracking().SingleAsync(x => x.WingId == wing.WingId)).IsActive;
            var activeFloors = await verify.Floors.CountAsync(x => x.WingId == wing.WingId && x.IsActive);
            Assert.False(!wingActive && activeFloors > 0);
        }
    }

    [Fact]
    public async Task Room_floor_assignment_racing_floor_deactivation_leaves_no_active_room_on_an_inactive_floor()
    {
        for (var round = 0; round < 4; round++)
        {
            await _fixture.ResetAndSeedAsync();
            var roomId = _fixture.Data.StudentA.RoomId;
            var floor = await Floors(f => f.CreateAsync(BranchA, null, 1, "Race"));

            // Both operations lock the floor row; hold it so they genuinely contend.
            var outcomes = await RunContendedAsync(
                FloorLock(floor.FloorId),
                () => Rooms(r => r.AssignFloorAsync(roomId, floor.FloorId)),
                () => Floors(f => f.DeactivateAsync(floor.FloorId)));

            Assert.Equal(1, outcomes.Count(e => e is null));
            await using var verify = _fixture.CreateDbContext();
            var floorActive = (await verify.Floors.AsNoTracking().SingleAsync(x => x.FloorId == floor.FloorId)).IsActive;
            var activeRooms = await verify.Rooms.CountAsync(x => x.FloorId == floor.FloorId && x.IsActive);
            Assert.False(!floorActive && activeRooms > 0);
        }
    }

    // ===================================================== Tenant isolation hardening

    [Fact]
    public async Task Room_floor_endpoints_never_reach_or_leak_another_tenants_rooms_and_floors()
    {
        await _fixture.ResetAndSeedAsync();
        var roomA = _fixture.Data.StudentA.RoomId;
        var roomB = _fixture.Data.StudentB.RoomId;
        var wingB = await Wings(w => w.CreateAsync(BranchB, "Secret B Wing", null), TenantB);
        var floorB = await Floors(f => f.CreateAsync(BranchB, wingB.WingId, 1, "Secret B Floor"), TenantB);
        await Rooms(r => r.AssignFloorAsync(roomB, floorB.FloorId), TenantB);
        var floorA = await Floors(f => f.CreateAsync(BranchA, null, 1, "A Floor"));
        await GrantAsync(_fixture.Data.Users["admin-a"], PermissionCodes.AssignRoomFloor);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.NotFound, (await AssignAsync(client, roomB, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AssignAsync(client, roomB, floorA.FloorId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AssignAsync(client, roomB, floorB.FloorId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AssignAsync(client, roomA, floorB.FloorId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/Room/{roomB}")).StatusCode);

        var foreignBranch = await client.GetAsync($"/api/Room/branch/{BranchB}");
        Assert.Equal(HttpStatusCode.OK, foreignBranch.StatusCode);
        Assert.Empty((await foreignBranch.Content.ReadFromJsonAsync<ApiResponse<List<RoomResponse>>>())!.Data!);
        var foreignFloorFilter = await client.GetAsync($"/api/Room/branch/{BranchA}?floorId={floorB.FloorId}");
        Assert.Empty((await foreignFloorFilter.Content.ReadFromJsonAsync<ApiResponse<List<RoomResponse>>>())!.Data!);
        var foreignWingFilter = await client.GetAsync($"/api/Room/branch/{BranchA}?wingId={wingB.WingId}");
        Assert.Empty((await foreignWingFilter.Content.ReadFromJsonAsync<ApiResponse<List<RoomResponse>>>())!.Data!);

        var all = await client.GetAsync("/api/Room");
        Assert.Equal(HttpStatusCode.OK, all.StatusCode);
        var raw = await all.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Secret B", raw);
        var rooms = (await all.Content.ReadFromJsonAsync<ApiResponse<List<RoomResponse>>>())!.Data!;
        Assert.All(rooms, room => Assert.NotEqual(roomB, room.RoomId));

        await using var verify = _fixture.CreateDbContext();
        Assert.Equal(floorB.FloorId, (await verify.Rooms.IgnoreQueryFilters().SingleAsync(x => x.RoomId == roomB)).FloorId);
        Assert.Null((await verify.Rooms.IgnoreQueryFilters().SingleAsync(x => x.RoomId == roomA)).FloorId);
    }

    [Fact]
    public async Task Room_assignment_service_rejects_floors_of_another_branch_or_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        var roomA = _fixture.Data.StudentA.RoomId;
        var otherBranch = await AddBranchAsync(TenantA, null, "RA-OTHER", isActive: true);
        var otherBranchFloor = await Floors(f => f.CreateAsync(otherBranch, null, 1, "Other"));
        var foreignFloor = await Floors(f => f.CreateAsync(BranchB, null, 1, "Foreign"), TenantB);

        await Assert.ThrowsAsync<NotFoundException>(() => Rooms(r => r.AssignFloorAsync(roomA, otherBranchFloor.FloorId)));
        await Assert.ThrowsAsync<NotFoundException>(() => Rooms(r => r.AssignFloorAsync(roomA, foreignFloor.FloorId)));
        await Assert.ThrowsAsync<NotFoundException>(
            () => Rooms(r => r.AssignFloorAsync(_fixture.Data.StudentB.RoomId, null)));

        await using var verify = _fixture.CreateDbContext();
        Assert.Null((await verify.Rooms.IgnoreQueryFilters().SingleAsync(x => x.RoomId == roomA)).FloorId);
    }

    [Fact]
    public async Task Database_rejects_cross_tenant_and_cross_branch_structure_links()
    {
        await _fixture.ResetAndSeedAsync();
        var wingA = await Wings(w => w.CreateAsync(BranchA, "A Wing", null));
        var wingB = await Wings(w => w.CreateAsync(BranchB, "B Wing", null), TenantB);
        var floorB = await Floors(f => f.CreateAsync(BranchB, null, 1, "B1"), TenantB);
        var otherBranch = await AddBranchAsync(TenantA, null, "DB-OTHER", isActive: true);
        var otherBranchFloor = await Floors(f => f.CreateAsync(otherBranch, null, 1, "Other"));
        var roomA = _fixture.Data.StudentA.RoomId;

        // Wing in tenant A pointing at tenant B's branch.
        await AssertForeignKeyViolationAsync(
            "INSERT INTO \"Wings\" (\"TenantId\", \"BranchId\", \"WingName\", \"IsActive\", \"CreatedAt\") VALUES (@t, @b, 'X', true, now())",
            ("t", TenantA), ("b", BranchB));
        // Floor in tenant A whose wing belongs to tenant B.
        await AssertForeignKeyViolationAsync(
            "INSERT INTO \"Floors\" (\"TenantId\", \"BranchId\", \"WingId\", \"FloorNumber\", \"FloorName\", \"IsActive\", \"CreatedAt\") VALUES (@t, @b, @w, 9, 'X', true, now())",
            ("t", TenantA), ("b", BranchA), ("w", wingB.WingId));
        // Floor whose wing belongs to another branch of the same tenant.
        await AssertForeignKeyViolationAsync(
            "INSERT INTO \"Floors\" (\"TenantId\", \"BranchId\", \"WingId\", \"FloorNumber\", \"FloorName\", \"IsActive\", \"CreatedAt\") VALUES (@t, @b, @w, 9, 'X', true, now())",
            ("t", TenantA), ("b", otherBranch), ("w", wingA.WingId));
        // Floor in tenant A pointing at tenant B's branch.
        await AssertForeignKeyViolationAsync(
            "INSERT INTO \"Floors\" (\"TenantId\", \"BranchId\", \"FloorNumber\", \"FloorName\", \"IsActive\", \"CreatedAt\") VALUES (@t, @b, 9, 'X', true, now())",
            ("t", TenantA), ("b", BranchB));
        // Room moved onto a floor of tenant B, or of another branch.
        await AssertForeignKeyViolationAsync(
            "UPDATE \"Rooms\" SET \"FloorId\" = @f WHERE \"RoomId\" = @r",
            ("f", floorB.FloorId), ("r", roomA));
        await AssertForeignKeyViolationAsync(
            "UPDATE \"Rooms\" SET \"FloorId\" = @f WHERE \"RoomId\" = @r",
            ("f", otherBranchFloor.FloorId), ("r", roomA));

        await using var verify = _fixture.CreateDbContext();
        Assert.Null((await verify.Rooms.IgnoreQueryFilters().SingleAsync(x => x.RoomId == roomA)).FloorId);
        Assert.Equal(2, await verify.Wings.IgnoreQueryFilters().CountAsync());
        Assert.Equal(2, await verify.Floors.IgnoreQueryFilters().CountAsync());
    }

    [Fact]
    public async Task Catalog_structure_tables_have_non_null_tenant_and_tenant_scoped_foreign_keys()
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();

        var nullable = new List<string>();
        await using (var command = new NpgsqlCommand(
                         """
                         SELECT table_name || '|' || is_nullable
                         FROM information_schema.columns
                         WHERE table_schema = 'public'
                           AND table_name IN ('Wings', 'Floors')
                           AND column_name = 'TenantId'
                         ORDER BY table_name
                         """,
                         connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                nullable.Add(reader.GetString(0));
            }
        }

        Assert.Equal(["Floors|NO", "Wings|NO"], nullable);

        var foreignKeys = new List<(string Name, bool HasTenant, bool ReferencesTenant, int Columns)>();
        await using (var command = new NpgsqlCommand(
                         """
                         SELECT con.conname,
                                EXISTS (SELECT 1 FROM unnest(con.conkey) k
                                        JOIN pg_attribute a ON a.attrelid = con.conrelid AND a.attnum = k
                                        WHERE a.attname = 'TenantId'),
                                EXISTS (SELECT 1 FROM unnest(con.confkey) k
                                        JOIN pg_attribute a ON a.attrelid = con.confrelid AND a.attnum = k
                                        WHERE a.attname = 'TenantId'),
                                array_length(con.conkey, 1)
                         FROM pg_constraint con
                         JOIN pg_class c ON c.oid = con.conrelid
                         JOIN pg_namespace n ON n.oid = c.relnamespace
                         WHERE con.contype = 'f'
                           AND n.nspname = 'public'
                           AND (c.relname IN ('Wings', 'Floors')
                                OR con.confrelid IN ('public."Wings"'::regclass, 'public."Floors"'::regclass))
                         ORDER BY con.conname
                         """,
                         connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                foreignKeys.Add((reader.GetString(0), reader.GetBoolean(1), reader.GetBoolean(2), reader.GetInt32(3)));
            }
        }

        // Wings -> branches, Floors -> branches, Floors -> Wings, Rooms -> Floors at least.
        Assert.True(foreignKeys.Count >= 4, string.Join(", ", foreignKeys.Select(x => x.Name)));
        Assert.All(foreignKeys, fk =>
        {
            Assert.True(fk.HasTenant, $"{fk.Name} does not include TenantId.");
            Assert.True(fk.ReferencesTenant, $"{fk.Name} does not reference TenantId.");
            Assert.True(fk.Columns >= 2, $"{fk.Name} is not composite.");
        });
    }

    [Fact]
    public async Task Wing_and_floor_have_tenant_query_filters_that_hide_other_tenants()
    {
        await _fixture.ResetAndSeedAsync();
        await Wings(w => w.CreateAsync(BranchA, "A Wing", null));
        await Floors(f => f.CreateAsync(BranchA, null, 1, "A1"));
        await Wings(w => w.CreateAsync(BranchB, "B Wing", null), TenantB);
        await Floors(f => f.CreateAsync(BranchB, null, 1, "B1"), TenantB);

        await using var context = _fixture.CreateDbContextForTenant(TenantA);
        Assert.NotEmpty(context.Model.FindEntityType(typeof(Wing))!.GetDeclaredQueryFilters());
        Assert.NotEmpty(context.Model.FindEntityType(typeof(Floor))!.GetDeclaredQueryFilters());

        Assert.All(await context.Wings.AsNoTracking().ToListAsync(), x => Assert.Equal(TenantA, x.TenantId));
        Assert.All(await context.Floors.AsNoTracking().ToListAsync(), x => Assert.Equal(TenantA, x.TenantId));
        Assert.Equal(1, await context.Wings.CountAsync());
        Assert.Equal(1, await context.Floors.CountAsync());
        Assert.Equal(2, await context.Wings.IgnoreQueryFilters().CountAsync());

        // The new branch-level counts are tenant-scoped as well.
        Assert.Equal(0, await new WingRepository(context).CountActiveByBranchAsync(BranchB, TenantA));
        Assert.Equal(0, await new FloorRepository(context).CountActiveByBranchAsync(BranchB, TenantA));
        Assert.Equal(1, await new WingRepository(context).CountActiveByBranchAsync(BranchA, TenantA));
        Assert.Equal(1, await new FloorRepository(context).CountActiveByBranchAsync(BranchA, TenantA));
    }

    [Fact]
    public async Task Structure_services_treat_another_tenants_ids_as_not_found()
    {
        await _fixture.ResetAndSeedAsync();
        var wingB = await Wings(w => w.CreateAsync(BranchB, "B Wing", null), TenantB);
        var floorB = await Floors(f => f.CreateAsync(BranchB, wingB.WingId, 1, "B1"), TenantB);

        Assert.Null(await Wings(w => w.GetByIdAsync(wingB.WingId)));
        Assert.Null(await Floors(f => f.GetByIdAsync(floorB.FloorId)));
        await Assert.ThrowsAsync<NotFoundException>(() => Wings(w => w.ListByBranchAsync(BranchB)));
        await Assert.ThrowsAsync<NotFoundException>(() => Floors(f => f.ListByBranchAsync(BranchB)));
        await Assert.ThrowsAsync<NotFoundException>(() => Floors(f => f.ListByWingAsync(BranchB, wingB.WingId)));
        await Assert.ThrowsAsync<NotFoundException>(() => Wings(w => w.UpdateAsync(wingB.WingId, "Hijack", null)));
        await Assert.ThrowsAsync<NotFoundException>(() => Wings(w => w.DeactivateAsync(wingB.WingId)));
        await Assert.ThrowsAsync<NotFoundException>(() => Wings(w => w.ReactivateAsync(wingB.WingId)));
        await Assert.ThrowsAsync<NotFoundException>(() => Floors(f => f.UpdateAsync(floorB.FloorId, 5, "Hijack")));
        await Assert.ThrowsAsync<NotFoundException>(() => Floors(f => f.DeactivateAsync(floorB.FloorId)));
        await Assert.ThrowsAsync<NotFoundException>(() => Floors(f => f.ReactivateAsync(floorB.FloorId)));
        await Assert.ThrowsAsync<NotFoundException>(() => Wings(w => w.CreateAsync(BranchB, "X", null)));
        await Assert.ThrowsAsync<NotFoundException>(() => Floors(f => f.CreateAsync(BranchA, wingB.WingId, 2, "X")));

        await using var verify = _fixture.CreateDbContext();
        var wing = await verify.Wings.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.WingId == wingB.WingId);
        var floor = await verify.Floors.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.FloorId == floorB.FloorId);
        Assert.Equal(("B Wing", true), (wing.WingName, wing.IsActive));
        Assert.Equal(("B1", 1, true), (floor.FloorName, floor.FloorNumber, floor.IsActive));
    }

    // ================================================================== helpers

    private sealed record RowLock(string Sql, long Id);

    private static RowLock BranchLock(long branchId) =>
        new("SELECT 1 FROM public.branches WHERE \"BranchId\" = @id FOR UPDATE", branchId);

    private static RowLock FloorLock(long floorId) =>
        new("SELECT 1 FROM public.\"Floors\" WHERE \"FloorId\" = @id FOR UPDATE", floorId);

    /// <summary>
    /// Holds one row lock from a separate transaction while the operations start,
    /// so all of them queue on it and then genuinely contend. Returns each
    /// operation's exception (null on success), in the order given. A deadlock,
    /// timeout or any non-business failure fails the test.
    /// </summary>
    private async Task<List<Exception?>> RunContendedAsync(RowLock rowLock, params Func<Task>[] operations)
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using (var lockCommand = new NpgsqlCommand(rowLock.Sql, connection, transaction))
        {
            lockCommand.Parameters.AddWithValue("id", rowLock.Id);
            await lockCommand.ExecuteScalarAsync();
        }

        var tasks = operations
            .Select(operation => Task.Run(async () =>
            {
                try
                {
                    await operation();
                    return (Exception?)null;
                }
                catch (Exception exception)
                {
                    return exception;
                }
            }))
            .ToList();

        await Task.Delay(300);
        await transaction.CommitAsync();

        var results = (await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(30))).ToList();
        Assert.All(results, e => Assert.True(
            e is null or BusinessRuleException,
            $"Unexpected failure: {e}"));
        return results;
    }

    private async Task AssertHostelRaceOutcomeAsync(
        long hostelId,
        long branchId,
        bool createSucceeded,
        Exception? hostelOutcome)
    {
        await using var verify = _fixture.CreateDbContext();
        var hostelActive = (await verify.Hostels.IgnoreQueryFilters().AsNoTracking()
            .SingleAsync(x => x.HostelId == hostelId)).IsActive;
        var branchActive = (await verify.Branches.IgnoreQueryFilters().AsNoTracking()
            .SingleAsync(x => x.BranchId == branchId)).IsActive;

        if (createSucceeded)
        {
            // The create won; the hostel deactivation was blocked and changed nothing.
            Assert.StartsWith(HostelBlockMessage, hostelOutcome!.Message);
            Assert.True(hostelActive);
            Assert.True(branchActive);
        }
        else
        {
            Assert.Null(hostelOutcome);
            Assert.False(hostelActive);
            Assert.False(branchActive);
        }

        await AssertNoActiveStructureUnderInactiveBranchAsync(branchId);
    }

    private async Task AssertNoActiveStructureUnderInactiveBranchAsync(long branchId)
    {
        await using var verify = _fixture.CreateDbContext();
        var branchActive = (await verify.Branches.IgnoreQueryFilters().AsNoTracking()
            .SingleAsync(x => x.BranchId == branchId)).IsActive;
        if (branchActive)
        {
            return;
        }

        Assert.Equal(0, await verify.Wings.IgnoreQueryFilters().CountAsync(x => x.BranchId == branchId && x.IsActive));
        Assert.Equal(0, await verify.Floors.IgnoreQueryFilters().CountAsync(x => x.BranchId == branchId && x.IsActive));
    }

    private async Task AssertForeignKeyViolationAsync(string sql, params (string Name, long Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, error.SqlState);
    }

    private async Task<T> Wings<T>(Func<IWingService, Task<T>> action, long? tenantId = null)
    {
        var tenant = tenantId ?? TenantA;
        await using var context = _fixture.CreateDbContextForTenant(tenant);
        var currentUser = CurrentUser(tenant);
        var service = new WingService(
            new WingRepository(context),
            new BranchRepository(context),
            new AuditLogService(new AuditLogRepository(context), currentUser),
            new UnitOfWork(context, new TenantContext(tenant)),
            currentUser);
        return await action(service);
    }

    private Task Wings(Func<IWingService, Task> action, long? tenantId = null) =>
        Wings(async service =>
        {
            await action(service);
            return true;
        }, tenantId);

    private async Task<T> Floors<T>(Func<IFloorService, Task<T>> action, long? tenantId = null)
    {
        var tenant = tenantId ?? TenantA;
        await using var context = _fixture.CreateDbContextForTenant(tenant);
        var currentUser = CurrentUser(tenant);
        var service = new FloorService(
            new FloorRepository(context),
            new WingRepository(context),
            new BranchRepository(context),
            new AuditLogService(new AuditLogRepository(context), currentUser),
            new UnitOfWork(context, new TenantContext(tenant)),
            currentUser);
        return await action(service);
    }

    private Task Floors(Func<IFloorService, Task> action, long? tenantId = null) =>
        Floors(async service =>
        {
            await action(service);
            return true;
        }, tenantId);

    private async Task Branches(Func<IBranchService, Task> action, long? tenantId = null)
    {
        var tenant = tenantId ?? TenantA;
        await using var context = _fixture.CreateDbContextForTenant(tenant);
        var currentUser = CurrentUser(tenant);
        var service = new BranchService(
            new BranchRepository(context),
            new HostelRepository(context),
            new AuditLogService(new AuditLogRepository(context), currentUser),
            new UnitOfWork(context, new TenantContext(tenant)),
            currentUser,
            // Only branch creation uses the subscription quota; not called here.
            null!,
            new WingRepository(context),
            new FloorRepository(context));
        await action(service);
    }

    private async Task Hostels(Func<IHostelService, Task> action)
    {
        await using var context = _fixture.CreateDbContextForTenant(TenantA);
        var currentUser = CurrentUser(TenantA);
        var service = new HostelService(
            new HostelRepository(context),
            new BranchRepository(context),
            new AuditLogService(new AuditLogRepository(context), currentUser),
            new UnitOfWork(context, new TenantContext(TenantA)),
            // Only hostel creation uses the subscription quota; not called here.
            null!,
            currentUser,
            new WingRepository(context),
            new FloorRepository(context));
        await action(service);
    }

    private async Task Rooms(Func<IRoomService, Task> action, long? tenantId = null)
    {
        var tenant = tenantId ?? TenantA;
        await using var context = _fixture.CreateDbContextForTenant(tenant);
        var currentUser = CurrentUser(tenant);
        var service = new RoomService(
            new RoomRepository(context),
            new BranchRepository(context),
            new FloorRepository(context),
            new AuditLogService(new AuditLogRepository(context), currentUser),
            new UnitOfWork(context, new TenantContext(tenant)),
            currentUser);
        await action(service);
    }

    private TestCurrentUser CurrentUser(long tenantId) =>
        new(tenantId, tenantId == TenantA ? ActorA : ActorB);

    private async Task AssertBranchActiveAsync(long branchId, bool expected)
    {
        await using var context = _fixture.CreateDbContext();
        Assert.Equal(expected, (await context.Branches.IgnoreQueryFilters().AsNoTracking()
            .SingleAsync(x => x.BranchId == branchId)).IsActive);
    }

    private async Task<int> CountBranchDeactivateAuditsAsync(long branchId)
    {
        await using var context = _fixture.CreateDbContext();
        return await context.AuditLogs.IgnoreQueryFilters().CountAsync(a =>
            a.ModuleName == "Branch" &&
            a.ActionName == "Deactivate" &&
            a.EntityId == branchId);
    }

    private async Task AssertHostelActiveAsync(long hostelId, bool expected)
    {
        await using var context = _fixture.CreateDbContext();
        Assert.Equal(expected, (await context.Hostels.IgnoreQueryFilters().AsNoTracking()
            .SingleAsync(x => x.HostelId == hostelId)).IsActive);
    }

    private async Task<int> CountHostelDeactivateAuditsAsync(long hostelId)
    {
        await using var context = _fixture.CreateDbContext();
        return await context.AuditLogs.IgnoreQueryFilters().CountAsync(a =>
            a.ModuleName == "Hostel" &&
            a.ActionName == "Deactivate" &&
            a.EntityId == hostelId);
    }

    /// <summary>A blocked hostel deactivation changes no state and writes no audit.</summary>
    private async Task AssertHostelUnchangedAsync(long hostelId, params long[] branchIds)
    {
        await AssertHostelActiveAsync(hostelId, true);
        Assert.Equal(0, await CountHostelDeactivateAuditsAsync(hostelId));
        foreach (var branchId in branchIds)
        {
            await AssertBranchActiveAsync(branchId, true);
            Assert.Equal(0, await CountBranchDeactivateAuditsAsync(branchId));
        }
    }

    private async Task SetBranchActiveAsync(long branchId, bool isActive)
    {
        await using var context = _fixture.CreateDbContext();
        await context.Branches.IgnoreQueryFilters()
            .Where(x => x.BranchId == branchId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, isActive));
    }

    private async Task<long> AddHostelAsync(long tenantId, string name)
    {
        await using var context = _fixture.CreateDbContext();
        var hostel = new Hostel
        {
            TenantId = tenantId,
            HostelName = name,
            HostelCode = $"H-{Guid.NewGuid():N}",
            Address = "Test address",
            IsActive = true,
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

    private async Task GrantAsync(User user, string permissionCode)
    {
        await using var context = _fixture.CreateDbContextForTenant(user.TenantId);
        context.RolePermissionGrants.Add(new RolePermissionGrant
        {
            RoleId = user.RoleId,
            PermissionCode = permissionCode
        });
        await context.SaveChangesAsync();
    }

    private static Task<HttpResponseMessage> AssignAsync(HttpClient client, long roomId, long? floorId) =>
        client.PatchAsJsonAsync($"/api/Room/{roomId}/floor", new { floorId });

    private sealed class TenantContext(long tenantId) : ITenantExecutionContext
    {
        public long TenantId => tenantId;
    }

    private sealed class TestCurrentUser(long tenantId, long userId) : ICurrentUserService
    {
        public long TenantId => tenantId;
        public long UserId => userId;
        public long RoleId => 1;
        public long SessionId => 1;
        public string Username => "wing-floor-hardening-test";
    }
}
