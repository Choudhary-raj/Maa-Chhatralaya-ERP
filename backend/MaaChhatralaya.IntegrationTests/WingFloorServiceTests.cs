using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Services;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Service-level tests for the optional Wing/Floor structure (Commit 4): active-parent
/// rules, duplicate checks, D2 deactivation block, idempotent lifecycle with audit only
/// on state change, tenant isolation and Branch -> Wing -> Floor lock ordering.
/// Every operation runs on a fresh DbContext, as one API request would.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class WingFloorServiceTests
{
    private readonly PostgresFixture _fixture;

    public WingFloorServiceTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private long TenantA => _fixture.Data.TenantA.TenantId;

    private long TenantB => _fixture.Data.TenantB.TenantId;

    private long BranchA => _fixture.Data.StudentA.BranchId;

    private long BranchB => _fixture.Data.StudentB.BranchId;

    private long ActorA => _fixture.Data.Users["admin-a"].UserId;

    private long ActorB => _fixture.Data.Users["superadmin-b"].UserId;

    // ---------- DI ----------

    [Fact]
    public void Services_are_registered_in_dependency_injection()
    {
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var scope = factory.Services.CreateScope();

        Assert.IsType<WingService>(scope.ServiceProvider.GetRequiredService<IWingService>());
        Assert.IsType<FloorService>(scope.ServiceProvider.GetRequiredService<IFloorService>());
    }

    // ---------- create ----------

    [Fact]
    public async Task Create_wing_and_floors_happy_path_with_audit()
    {
        await _fixture.ResetAndSeedAsync();

        var wing = await Wings(w => w.CreateAsync(BranchA, "North Wing", "  N  "));
        Assert.True(wing.WingId > 0);
        Assert.True(wing.IsActive);
        Assert.Equal("N", wing.WingCode);
        Assert.Equal(TenantA, wing.TenantId);

        var inWing = await Floors(f => f.CreateAsync(BranchA, wing.WingId, 1, "First"));
        var noWing = await Floors(f => f.CreateAsync(BranchA, null, 1, "Ground annexe"));
        Assert.Equal(wing.WingId, inWing.WingId);
        Assert.Null(noWing.WingId);
        Assert.True(inWing.IsActive && noWing.IsActive);

        await using var verify = _fixture.CreateDbContext();
        var storedWing = await verify.Wings.AsNoTracking().SingleAsync(x => x.WingId == wing.WingId);
        Assert.True(storedWing.IsActive);
        Assert.Equal(2, await verify.Floors.CountAsync(x => x.IsActive));

        var audits = await AuditsAsync();
        Assert.Collection(
            audits,
            a => AssertAudit(a, "Wing", "Create", wing.WingId, TenantA, ActorA),
            a => AssertAudit(a, "Floor", "Create", inWing.FloorId, TenantA, ActorA),
            a => AssertAudit(a, "Floor", "Create", noWing.FloorId, TenantA, ActorA));

        Assert.Equal(wing.WingId, (await Wings(w => w.GetByIdAsync(wing.WingId)))!.WingId);
        Assert.Equal([wing.WingId], (await Wings(w => w.ListByBranchAsync(BranchA))).Select(x => x.WingId));
        Assert.Equal(2, (await Floors(f => f.ListByBranchAsync(BranchA))).Count);
        Assert.Equal([inWing.FloorId], (await Floors(f => f.ListByWingAsync(BranchA, wing.WingId))).Select(x => x.FloorId));
        Assert.Equal([noWing.FloorId], (await Floors(f => f.ListByWingAsync(BranchA, null))).Select(x => x.FloorId));
    }

    [Fact]
    public async Task Create_under_inactive_parent_is_rejected_without_audit()
    {
        await _fixture.ResetAndSeedAsync();
        var inactiveWing = await Wings(w => w.CreateAsync(BranchA, "Old", null));
        await Wings(w => w.DeactivateAsync(inactiveWing.WingId));
        var auditsBefore = (await AuditsAsync()).Count;

        var floorUnderInactiveWing = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Floors(f => f.CreateAsync(BranchA, inactiveWing.WingId, 1, "F1")));
        Assert.Equal("Wing is inactive.", floorUnderInactiveWing.Message);

        await SetBranchActiveAsync(BranchA, false);

        var wingUnderInactiveBranch = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Wings(w => w.CreateAsync(BranchA, "New", null)));
        Assert.Equal("Branch is inactive.", wingUnderInactiveBranch.Message);

        var floorUnderInactiveBranch = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Floors(f => f.CreateAsync(BranchA, null, 1, "F1")));
        Assert.Equal("Branch is inactive.", floorUnderInactiveBranch.Message);

        await using var verify = _fixture.CreateDbContext();
        Assert.Equal(1, await verify.Wings.CountAsync());
        Assert.Equal(0, await verify.Floors.CountAsync());
        Assert.Equal(auditsBefore, (await AuditsAsync()).Count);
    }

    [Fact]
    public async Task Create_with_missing_or_foreign_parent_is_not_found()
    {
        await _fixture.ResetAndSeedAsync();
        var wingB = await Wings(w => w.CreateAsync(BranchB, "B Wing", null), TenantB);
        var otherBranchA = await SeedBranchAsync(TenantA, "A2");
        var wingOtherBranch = await Wings(w => w.CreateAsync(otherBranchA, "Elsewhere", null));

        await Assert.ThrowsAsync<NotFoundException>(
            () => Wings(w => w.CreateAsync(long.MaxValue, "X", null)));
        await Assert.ThrowsAsync<NotFoundException>(
            () => Wings(w => w.CreateAsync(BranchB, "X", null)));
        await Assert.ThrowsAsync<NotFoundException>(
            () => Floors(f => f.CreateAsync(BranchB, null, 1, "X")));
        await Assert.ThrowsAsync<NotFoundException>(
            () => Floors(f => f.CreateAsync(BranchA, wingB.WingId, 1, "X")));
        await Assert.ThrowsAsync<NotFoundException>(
            () => Floors(f => f.CreateAsync(BranchA, wingOtherBranch.WingId, 1, "X")));
        await Assert.ThrowsAsync<NotFoundException>(
            () => Floors(f => f.CreateAsync(BranchA, long.MaxValue, 1, "X")));

        await using var verify = _fixture.CreateDbContext();
        Assert.Equal(0, await verify.Floors.IgnoreQueryFilters().CountAsync());
    }

    [Fact]
    public async Task Create_rejects_blank_or_too_long_names()
    {
        await _fixture.ResetAndSeedAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => Wings(w => w.CreateAsync(BranchA, "   ", null)));
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => Wings(w => w.CreateAsync(BranchA, new string('w', 201), null)));
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => Wings(w => w.CreateAsync(BranchA, "Ok", new string('c', 51))));
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => Floors(f => f.CreateAsync(BranchA, null, 1, "  ")));
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => Floors(f => f.CreateAsync(BranchA, null, 1, new string('f', 101))));

        var blankCode = await Wings(w => w.CreateAsync(BranchA, "Blank code", "   "));
        Assert.Null(blankCode.WingCode);
    }

    // ---------- duplicates ----------

    [Fact]
    public async Task Duplicate_wing_name_and_code_are_rejected_and_inactive_reserves()
    {
        await _fixture.ResetAndSeedAsync();
        var north = await Wings(w => w.CreateAsync(BranchA, "North  Wing", "N"));
        await Wings(w => w.DeactivateAsync(north.WingId));

        var name = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Wings(w => w.CreateAsync(BranchA, "  north WING ", null)));
        Assert.Equal(StructureDuplicates.WingNameMessage, name.Message);

        var code = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Wings(w => w.CreateAsync(BranchA, "South", " N ")));
        Assert.Equal(StructureDuplicates.WingCodeMessage, code.Message);

        // Same name and code are fine in another branch and another tenant.
        var otherBranch = await SeedBranchAsync(TenantA, "A2");
        await Wings(w => w.CreateAsync(otherBranch, "North Wing", "N"));
        await Wings(w => w.CreateAsync(BranchB, "North Wing", "N"), TenantB);
    }

    [Fact]
    public async Task Duplicate_floor_number_is_scoped_per_wing_and_per_no_wing()
    {
        await _fixture.ResetAndSeedAsync();
        var east = await Wings(w => w.CreateAsync(BranchA, "East", null));
        var west = await Wings(w => w.CreateAsync(BranchA, "West", null));
        var eastOne = await Floors(f => f.CreateAsync(BranchA, east.WingId, 1, "E1"));
        await Floors(f => f.CreateAsync(BranchA, west.WingId, 1, "W1"));
        await Floors(f => f.CreateAsync(BranchA, null, 1, "Main 1"));
        await Floors(f => f.DeactivateAsync(eastOne.FloorId));

        var inWing = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Floors(f => f.CreateAsync(BranchA, east.WingId, 1, "again")));
        Assert.Equal(StructureDuplicates.FloorNumberInWingMessage, inWing.Message);

        var noWing = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Floors(f => f.CreateAsync(BranchA, null, 1, "again")));
        Assert.Equal(StructureDuplicates.FloorNumberWithoutWingMessage, noWing.Message);

        // Basement / ground numbering is allowed.
        await Floors(f => f.CreateAsync(BranchA, null, 0, "Ground"));
        await Floors(f => f.CreateAsync(BranchA, null, -1, "Basement"));
    }

    // ---------- update ----------

    [Fact]
    public async Task Update_wing_rejects_duplicates_excludes_self_and_audits_only_changes()
    {
        await _fixture.ResetAndSeedAsync();
        var north = await Wings(w => w.CreateAsync(BranchA, "North", "N"));
        var south = await Wings(w => w.CreateAsync(BranchA, "South", "S"));

        var name = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Wings(w => w.UpdateAsync(south.WingId, " NORTH ", "S")));
        Assert.Equal(StructureDuplicates.WingNameMessage, name.Message);
        var code = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Wings(w => w.UpdateAsync(south.WingId, "South", "N")));
        Assert.Equal(StructureDuplicates.WingCodeMessage, code.Message);

        // No change: no audit.
        var unchanged = await Wings(w => w.UpdateAsync(north.WingId, "North", "N"));
        Assert.Equal("North", unchanged.WingName);
        Assert.Equal(2, (await AuditsAsync()).Count);

        // Own name in another case: excluded from the duplicate check.
        var renamed = await Wings(w => w.UpdateAsync(north.WingId, "NORTH", null));
        Assert.Equal("NORTH", renamed.WingName);
        Assert.Null(renamed.WingCode);

        var audits = await AuditsAsync();
        Assert.Equal(3, audits.Count);
        AssertAudit(audits[2], "Wing", "Update", north.WingId, TenantA, ActorA);

        await using var verify = _fixture.CreateDbContext();
        var stored = await verify.Wings.AsNoTracking().SingleAsync(x => x.WingId == north.WingId);
        Assert.Equal("NORTH", stored.WingName);
        Assert.Null(stored.WingCode);

        await Assert.ThrowsAsync<NotFoundException>(
            () => Wings(w => w.UpdateAsync(long.MaxValue, "X", null)));
    }

    [Fact]
    public async Task Update_floor_rejects_duplicate_number_excludes_self_and_audits_only_changes()
    {
        await _fixture.ResetAndSeedAsync();
        var wing = await Wings(w => w.CreateAsync(BranchA, "East", null));
        var one = await Floors(f => f.CreateAsync(BranchA, wing.WingId, 1, "One"));
        var two = await Floors(f => f.CreateAsync(BranchA, wing.WingId, 2, "Two"));
        var plain = await Floors(f => f.CreateAsync(BranchA, null, 3, "Three"));

        var duplicate = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Floors(f => f.UpdateAsync(two.FloorId, 1, "Two")));
        Assert.Equal(StructureDuplicates.FloorNumberInWingMessage, duplicate.Message);

        // Number 1 exists only in the wing; a no-wing floor may use it.
        var moved = await Floors(f => f.UpdateAsync(plain.FloorId, 1, "Three"));
        Assert.Equal(1, moved.FloorNumber);
        Assert.Null(moved.WingId);

        var auditsBefore = (await AuditsAsync()).Count;
        await Floors(f => f.UpdateAsync(one.FloorId, 1, "One"));
        Assert.Equal(auditsBefore, (await AuditsAsync()).Count);

        var renamed = await Floors(f => f.UpdateAsync(one.FloorId, 1, "First"));
        Assert.Equal("First", renamed.FloorName);
        Assert.Equal(wing.WingId, renamed.WingId);

        var audits = await AuditsAsync();
        Assert.Equal(auditsBefore + 1, audits.Count);
        AssertAudit(audits[^1], "Floor", "Update", one.FloorId, TenantA, ActorA);
    }

    // ---------- deactivate / reactivate ----------

    [Fact]
    public async Task Wing_deactivate_is_blocked_by_active_floors_only()
    {
        await _fixture.ResetAndSeedAsync();
        var wing = await Wings(w => w.CreateAsync(BranchA, "East", null));
        var floor = await Floors(f => f.CreateAsync(BranchA, wing.WingId, 1, "E1"));

        var blocked = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Wings(w => w.DeactivateAsync(wing.WingId)));
        Assert.Contains("active floors", blocked.Message);

        await Floors(f => f.DeactivateAsync(floor.FloorId));
        await Wings(w => w.DeactivateAsync(wing.WingId));

        Assert.False((await Wings(w => w.GetByIdAsync(wing.WingId)))!.IsActive);
    }

    [Fact]
    public async Task Floor_deactivate_is_blocked_by_active_rooms_only()
    {
        await _fixture.ResetAndSeedAsync();
        var floor = await Floors(f => f.CreateAsync(BranchA, null, 1, "F1"));
        var roomId = await SeedRoomAsync(floor.FloorId, "S-101", isActive: true);
        await SeedRoomAsync(floor.FloorId, "S-102", isActive: false);

        var blocked = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Floors(f => f.DeactivateAsync(floor.FloorId)));
        Assert.Contains("active rooms (1)", blocked.Message);

        await using (var context = _fixture.CreateDbContext())
        {
            await context.Rooms.Where(x => x.RoomId == roomId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
        }

        await Floors(f => f.DeactivateAsync(floor.FloorId));
        Assert.False((await Floors(f => f.GetByIdAsync(floor.FloorId)))!.IsActive);
    }

    [Fact]
    public async Task Reactivate_requires_active_parents()
    {
        await _fixture.ResetAndSeedAsync();
        var wing = await Wings(w => w.CreateAsync(BranchA, "East", null));
        var floor = await Floors(f => f.CreateAsync(BranchA, wing.WingId, 1, "E1"));
        await Floors(f => f.DeactivateAsync(floor.FloorId));
        await Wings(w => w.DeactivateAsync(wing.WingId));

        var wingInactive = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Floors(f => f.ReactivateAsync(floor.FloorId)));
        Assert.Equal("Wing is inactive.", wingInactive.Message);

        await SetBranchActiveAsync(BranchA, false);

        var branchInactiveForWing = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Wings(w => w.ReactivateAsync(wing.WingId)));
        Assert.Equal("Branch is inactive.", branchInactiveForWing.Message);
        var branchInactiveForFloor = await Assert.ThrowsAsync<BusinessRuleException>(
            () => Floors(f => f.ReactivateAsync(floor.FloorId)));
        Assert.Equal("Branch is inactive.", branchInactiveForFloor.Message);

        await SetBranchActiveAsync(BranchA, true);
        await Wings(w => w.ReactivateAsync(wing.WingId));
        await Floors(f => f.ReactivateAsync(floor.FloorId));

        Assert.True((await Wings(w => w.GetByIdAsync(wing.WingId)))!.IsActive);
        Assert.True((await Floors(f => f.GetByIdAsync(floor.FloorId)))!.IsActive);
    }

    [Fact]
    public async Task Lifecycle_is_idempotent_and_audits_exactly_once_per_state_change()
    {
        await _fixture.ResetAndSeedAsync();
        var wing = await Wings(w => w.CreateAsync(BranchA, "East", null));
        var floor = await Floors(f => f.CreateAsync(BranchA, wing.WingId, 1, "E1"));

        // Reactivating active entities: no-op, no audit.
        await Floors(f => f.ReactivateAsync(floor.FloorId));
        await Wings(w => w.ReactivateAsync(wing.WingId));
        Assert.Equal(2, (await AuditsAsync()).Count);

        await Floors(f => f.DeactivateAsync(floor.FloorId));
        await Floors(f => f.DeactivateAsync(floor.FloorId));
        await Wings(w => w.DeactivateAsync(wing.WingId));
        await Wings(w => w.DeactivateAsync(wing.WingId));
        await Wings(w => w.ReactivateAsync(wing.WingId));
        await Wings(w => w.ReactivateAsync(wing.WingId));
        await Floors(f => f.ReactivateAsync(floor.FloorId));
        await Floors(f => f.ReactivateAsync(floor.FloorId));

        var audits = await AuditsAsync();
        Assert.Equal(6, audits.Count);
        AssertAudit(audits[2], "Floor", "Deactivate", floor.FloorId, TenantA, ActorA);
        AssertAudit(audits[3], "Wing", "Deactivate", wing.WingId, TenantA, ActorA);
        AssertAudit(audits[4], "Wing", "Reactivate", wing.WingId, TenantA, ActorA);
        AssertAudit(audits[5], "Floor", "Reactivate", floor.FloorId, TenantA, ActorA);
    }

    // ---------- tenant isolation ----------

    [Fact]
    public async Task Other_tenant_ids_are_not_found_and_untouched()
    {
        await _fixture.ResetAndSeedAsync();
        var wingB = await Wings(w => w.CreateAsync(BranchB, "B Wing", "B"), TenantB);
        var floorB = await Floors(f => f.CreateAsync(BranchB, wingB.WingId, 1, "B1"), TenantB);
        var auditsBefore = (await AuditsAsync()).Count;

        Assert.Null(await Wings(w => w.GetByIdAsync(wingB.WingId)));
        Assert.Null(await Floors(f => f.GetByIdAsync(floorB.FloorId)));
        await Assert.ThrowsAsync<NotFoundException>(() => Wings(w => w.ListByBranchAsync(BranchB)));
        await Assert.ThrowsAsync<NotFoundException>(() => Floors(f => f.ListByBranchAsync(BranchB)));
        await Assert.ThrowsAsync<NotFoundException>(() => Floors(f => f.ListByWingAsync(BranchA, wingB.WingId)));

        await Assert.ThrowsAsync<NotFoundException>(() => Wings(w => w.UpdateAsync(wingB.WingId, "Hacked", null)));
        await Assert.ThrowsAsync<NotFoundException>(() => Wings(w => w.DeactivateAsync(wingB.WingId)));
        await Assert.ThrowsAsync<NotFoundException>(() => Wings(w => w.ReactivateAsync(wingB.WingId)));
        await Assert.ThrowsAsync<NotFoundException>(() => Floors(f => f.UpdateAsync(floorB.FloorId, 9, "Hacked")));
        await Assert.ThrowsAsync<NotFoundException>(() => Floors(f => f.DeactivateAsync(floorB.FloorId)));
        await Assert.ThrowsAsync<NotFoundException>(() => Floors(f => f.ReactivateAsync(floorB.FloorId)));

        await using var verify = _fixture.CreateDbContextForTenant(TenantB);
        var storedWing = await verify.Wings.AsNoTracking().SingleAsync(x => x.WingId == wingB.WingId);
        var storedFloor = await verify.Floors.AsNoTracking().SingleAsync(x => x.FloorId == floorB.FloorId);
        Assert.Equal("B Wing", storedWing.WingName);
        Assert.True(storedWing.IsActive);
        Assert.Equal(1, storedFloor.FloorNumber);
        Assert.True(storedFloor.IsActive);
        Assert.Equal(auditsBefore, (await AuditsAsync()).Count);

        var auditsB = await AuditsAsync(TenantB);
        Assert.All(auditsB, a => Assert.Equal(ActorB, a.UserId));
    }

    [Fact]
    public async Task Invalid_tenant_context_is_rejected()
    {
        await _fixture.ResetAndSeedAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => Wings(w => w.CreateAsync(BranchA, "X", null), tenantId: 0));
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => Floors(f => f.ListByBranchAsync(BranchA), tenantId: 0));
    }

    // ---------- concurrency ----------

    [Fact]
    public async Task Parallel_deactivations_change_state_and_audit_once()
    {
        await _fixture.ResetAndSeedAsync();
        var wing = await Wings(w => w.CreateAsync(BranchA, "East", null));
        var floor = await Floors(f => f.CreateAsync(BranchA, wing.WingId, 1, "E1"));

        await RunContendedAsync(
            () => Floors(f => f.DeactivateAsync(floor.FloorId)),
            () => Floors(f => f.DeactivateAsync(floor.FloorId)),
            () => Floors(f => f.DeactivateAsync(floor.FloorId)));
        await RunContendedAsync(
            () => Wings(w => w.DeactivateAsync(wing.WingId)),
            () => Wings(w => w.DeactivateAsync(wing.WingId)),
            () => Wings(w => w.DeactivateAsync(wing.WingId)));

        var audits = await AuditsAsync();
        Assert.Single(audits, a => a.ActionName == "Deactivate" && a.ModuleName == "Floor");
        Assert.Single(audits, a => a.ActionName == "Deactivate" && a.ModuleName == "Wing");
        Assert.False((await Wings(w => w.GetByIdAsync(wing.WingId)))!.IsActive);
    }

    [Fact]
    public async Task Floor_create_racing_wing_deactivate_stays_consistent_without_deadlock()
    {
        for (var round = 0; round < 5; round++)
        {
            await _fixture.ResetAndSeedAsync();
            var wing = await Wings(w => w.CreateAsync(BranchA, "Race", null));

            var outcomes = await RunContendedAsync(
                () => Floors(f => f.CreateAsync(BranchA, wing.WingId, 1, "R1")),
                () => Wings(w => w.DeactivateAsync(wing.WingId)));

            await using var verify = _fixture.CreateDbContext();
            var wingActive = (await verify.Wings.AsNoTracking().SingleAsync(x => x.WingId == wing.WingId)).IsActive;
            var activeFloors = await verify.Floors.CountAsync(x => x.WingId == wing.WingId && x.IsActive);

            // Exactly one of the two wins; never an active floor under an inactive wing.
            Assert.False(!wingActive && activeFloors > 0);
            Assert.Equal(1, outcomes.Count(e => e is null));
            Assert.All(outcomes.Where(e => e is not null), e => Assert.IsType<BusinessRuleException>(e));
            if (wingActive)
            {
                Assert.Equal(1, activeFloors);
            }
        }
    }

    [Fact]
    public async Task Floor_reactivate_racing_wing_deactivate_stays_consistent()
    {
        for (var round = 0; round < 5; round++)
        {
            await _fixture.ResetAndSeedAsync();
            var wing = await Wings(w => w.CreateAsync(BranchA, "Race", null));
            var floor = await Floors(f => f.CreateAsync(BranchA, wing.WingId, 1, "R1"));
            await Floors(f => f.DeactivateAsync(floor.FloorId));

            var outcomes = await RunContendedAsync(
                () => Floors(f => f.ReactivateAsync(floor.FloorId)),
                () => Wings(w => w.DeactivateAsync(wing.WingId)));

            await using var verify = _fixture.CreateDbContext();
            var wingActive = (await verify.Wings.AsNoTracking().SingleAsync(x => x.WingId == wing.WingId)).IsActive;
            var floorActive = (await verify.Floors.AsNoTracking().SingleAsync(x => x.FloorId == floor.FloorId)).IsActive;

            Assert.False(!wingActive && floorActive);
            Assert.Equal(1, outcomes.Count(e => e is null));
            Assert.All(outcomes.Where(e => e is not null), e => Assert.IsType<BusinessRuleException>(e));
        }
    }

    [Fact]
    public async Task Wing_create_racing_branch_deactivate_completes_without_deadlock()
    {
        await _fixture.ResetAndSeedAsync();

        var outcomes = await RunContendedAsync(
            () => Wings(w => w.CreateAsync(BranchA, "Race", null)),
            () => Branches(b => b.DeactivateAsync(BranchA)));

        Assert.All(outcomes, e => Assert.True(e is null or BusinessRuleException, e?.ToString()));
        // Commit 7: an active wing now blocks branch deactivation, so exactly one of
        // the two operations wins and no active wing is left under an inactive branch.
        Assert.Equal(1, outcomes.Count(e => e is null));
        await using var verify = _fixture.CreateDbContext();
        var branchActive = (await verify.Branches.AsNoTracking().SingleAsync(x => x.BranchId == BranchA)).IsActive;
        var activeWings = await verify.Wings.AsNoTracking().CountAsync(x => x.BranchId == BranchA && x.IsActive);
        Assert.Equal(branchActive, activeWings == 1);
    }

    // ---------- helpers ----------

    /// <summary>
    /// Holds the branch row lock from a separate transaction while the operations
    /// start, so all of them queue on the same lock and then genuinely contend.
    /// Returns each operation's exception (null on success); a deadlock or any
    /// unexpected failure surfaces as a non-business exception.
    /// </summary>
    private async Task<List<Exception?>> RunContendedAsync(params Func<Task>[] operations)
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using (var lockCommand = new NpgsqlCommand(
                         "SELECT 1 FROM public.branches WHERE \"BranchId\" = @id FOR UPDATE",
                         connection,
                         transaction))
        {
            lockCommand.Parameters.AddWithValue("id", BranchA);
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

    private async Task Branches(Func<IBranchService, Task> action)
    {
        await using var context = _fixture.CreateDbContextForTenant(TenantA);
        var currentUser = CurrentUser(TenantA);
        var service = new BranchService(
            new BranchRepository(context),
            new HostelRepository(context),
            new AuditLogService(new AuditLogRepository(context), currentUser),
            new UnitOfWork(context, new TenantContext(TenantA)),
            currentUser,
            // Only branch creation uses the subscription quota; not called here.
            null!,
            new WingRepository(context),
            new FloorRepository(context));
        await action(service);
    }

    private TestCurrentUser CurrentUser(long tenantId) =>
        new(
            tenantId,
            tenantId == TenantA ? ActorA : tenantId == TenantB ? ActorB : 0);

    private async Task<List<AuditLog>> AuditsAsync(long? tenantId = null)
    {
        var tenant = tenantId ?? TenantA;
        await using var context = _fixture.CreateDbContextForTenant(tenant);
        return await context.AuditLogs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(a => a.TenantId == tenant &&
                        (a.ModuleName == "Wing" || a.ModuleName == "Floor"))
            .OrderBy(a => a.AuditLogId)
            .ToListAsync();
    }

    private static void AssertAudit(
        AuditLog audit,
        string module,
        string action,
        long entityId,
        long tenantId,
        long userId)
    {
        Assert.Equal(module, audit.ModuleName);
        Assert.Equal(action, audit.ActionName);
        Assert.Equal(module, audit.EntityName);
        Assert.Equal(entityId, audit.EntityId);
        Assert.Equal(tenantId, audit.TenantId);
        Assert.Equal(userId, audit.UserId);
        Assert.False(string.IsNullOrWhiteSpace(audit.Description));
    }

    private async Task SetBranchActiveAsync(long branchId, bool isActive)
    {
        await using var context = _fixture.CreateDbContext();
        await context.Branches
            .Where(x => x.BranchId == branchId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, isActive));
    }

    private async Task<long> SeedBranchAsync(long tenantId, string suffix)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var branch = new Branch
        {
            TenantId = tenantId,
            BranchCode = $"BR-{suffix}",
            BranchName = $"Branch {suffix}",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        return branch.BranchId;
    }

    private async Task<long> SeedRoomAsync(long floorId, string number, bool isActive)
    {
        await using var context = _fixture.CreateDbContext();
        var room = new Room
        {
            TenantId = TenantA,
            BranchId = BranchA,
            FloorId = floorId,
            RoomNumber = number,
            Capacity = 2,
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow
        };
        context.Rooms.Add(room);
        await context.SaveChangesAsync();
        return room.RoomId;
    }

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
        public string Username => "wing-floor-service-test";
    }
}
