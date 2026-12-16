using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Repository-level tests for the optional Wing/Floor structure (Commit 3):
/// tenant scoping, duplicate checks, unique-violation translation and child counts.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class WingFloorRepositoryTests
{
    private readonly PostgresFixture _fixture;

    public WingFloorRepositoryTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private long TenantA => _fixture.Data.TenantA.TenantId;

    private long TenantB => _fixture.Data.TenantB.TenantId;

    private long BranchA => _fixture.Data.StudentA.BranchId;

    private long BranchB => _fixture.Data.StudentB.BranchId;

    // ---------- DI ----------

    [Fact]
    public void Repositories_are_registered_in_dependency_injection()
    {
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var scope = factory.Services.CreateScope();

        Assert.IsType<WingRepository>(
            scope.ServiceProvider.GetRequiredService<IWingRepository>());
        Assert.IsType<FloorRepository>(
            scope.ServiceProvider.GetRequiredService<IFloorRepository>());
    }

    // ---------- Wing ----------

    [Fact]
    public async Task Wing_add_get_and_list_by_branch()
    {
        await _fixture.ResetAndSeedAsync();
        await using var context = _fixture.CreateDbContext();
        var repository = new WingRepository(context);

        var north = NewWing(TenantA, BranchA, "North", "N");
        var south = NewWing(TenantA, BranchA, "South", null);
        await repository.AddAsync(north);
        await repository.AddAsync(south);
        Assert.True(await repository.DeactivateAsync(south.WingId, TenantA));

        Assert.True(north.WingId > 0);
        Assert.Equal("North", (await repository.GetByIdAsync(north.WingId, TenantA))!.WingName);
        Assert.NotNull(await repository.GetByIdAsync(north.WingId, TenantA, BranchA));
        Assert.Null(await repository.GetByIdAsync(north.WingId, TenantA, BranchA + 100_000));
        Assert.Null(await repository.GetByIdAsync(long.MaxValue, TenantA));

        var active = await repository.ListByBranchAsync(TenantA, BranchA);
        Assert.Equal([north.WingId], active.Select(wing => wing.WingId));

        var all = await repository.ListByBranchAsync(TenantA, BranchA, includeInactive: true);
        Assert.Equal([north.WingId, south.WingId], all.Select(wing => wing.WingId));
    }

    [Fact]
    public async Task Wing_get_by_id_for_update_returns_the_row_in_tenant_only()
    {
        await _fixture.ResetAndSeedAsync();
        var wingId = await SeedWingAsync(TenantA, BranchA, "Locked");
        await using var context = _fixture.CreateDbContext();
        var repository = new WingRepository(context);
        await using var transaction = await context.Database.BeginTransactionAsync();

        Assert.Equal("Locked", (await repository.GetByIdForUpdateAsync(wingId, TenantA))!.WingName);
        Assert.Null(await repository.GetByIdForUpdateAsync(wingId, TenantB));
    }

    [Fact]
    public async Task Wing_name_exists_is_case_and_space_insensitive_and_inactive_reserves()
    {
        await _fixture.ResetAndSeedAsync();
        var activeId = await SeedWingAsync(TenantA, BranchA, "  North   Wing ");
        await SeedWingAsync(TenantA, BranchA, "Old Wing", isActive: false);
        await using var context = _fixture.CreateDbContext();
        var repository = new WingRepository(context);

        Assert.True(await repository.NameExistsAsync(
            TenantA, BranchA, WingNameNormalizer.Normalize("NORTH\u00A0wing")));
        Assert.True(await repository.NameExistsAsync(
            TenantA, BranchA, WingNameNormalizer.Normalize(" old WING")));
        Assert.False(await repository.NameExistsAsync(
            TenantA, BranchA, WingNameNormalizer.Normalize("North"), null));
        Assert.False(await repository.NameExistsAsync(
            TenantA, BranchA, WingNameNormalizer.Normalize("North Wing"), activeId));
    }

    [Fact]
    public async Task Wing_code_exists_per_branch_and_null_code_never_conflicts()
    {
        await _fixture.ResetAndSeedAsync();
        var coded = await SeedWingAsync(TenantA, BranchA, "Coded", "WA");
        await SeedWingAsync(TenantA, BranchA, "Uncoded A", null);
        await SeedWingAsync(TenantA, BranchA, "Uncoded B", null);
        var otherBranch = await SeedBranchAsync(TenantA, "A2");
        await using var context = _fixture.CreateDbContext();
        var repository = new WingRepository(context);

        Assert.True(await repository.WingCodeExistsAsync(TenantA, BranchA, "WA"));
        Assert.False(await repository.WingCodeExistsAsync(TenantA, BranchA, "WA", coded));
        Assert.False(await repository.WingCodeExistsAsync(TenantA, BranchA, null));
        Assert.False(await repository.WingCodeExistsAsync(TenantA, BranchA, string.Empty));
        Assert.False(await repository.WingCodeExistsAsync(TenantA, otherBranch, "WA"));
    }

    [Fact]
    public async Task Same_wing_name_and_code_are_allowed_in_another_branch_and_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        var otherBranch = await SeedBranchAsync(TenantA, "A2");
        await using var context = _fixture.CreateDbContext();
        var repository = new WingRepository(context);
        await repository.AddAsync(NewWing(TenantA, BranchA, "North", "N"));

        Assert.False(await repository.NameExistsAsync(
            TenantA, otherBranch, WingNameNormalizer.Normalize("north")));
        await repository.AddAsync(NewWing(TenantA, otherBranch, "NORTH", "N"));

        await using var contextB = _fixture.CreateDbContextForTenant(TenantB);
        await new WingRepository(contextB).AddAsync(NewWing(TenantB, BranchB, "north", "N"));

        var count = await context.Wings.IgnoreQueryFilters().CountAsync();
        Assert.Equal(3, count);
    }

    [Fact]
    public async Task Wing_add_translates_duplicate_name_and_code_violations()
    {
        await _fixture.ResetAndSeedAsync();
        await SeedWingAsync(TenantA, BranchA, "North", "N", isActive: false);

        await using (var context = _fixture.CreateDbContext())
        {
            var conflict = await Assert.ThrowsAsync<BusinessRuleException>(
                () => new WingRepository(context).AddAsync(
                    NewWing(TenantA, BranchA, " NORTH ", null)));
            Assert.Equal(StructureDuplicates.WingNameMessage, conflict.Message);
        }

        await using (var context = _fixture.CreateDbContext())
        {
            var conflict = await Assert.ThrowsAsync<BusinessRuleException>(
                () => new WingRepository(context).AddAsync(
                    NewWing(TenantA, BranchA, "South", "N")));
            Assert.Equal(StructureDuplicates.WingCodeMessage, conflict.Message);
        }
    }

    [Fact]
    public async Task Wing_update_translates_violations_and_allows_own_name()
    {
        await _fixture.ResetAndSeedAsync();
        var northId = await SeedWingAsync(TenantA, BranchA, "North", "N");
        var southId = await SeedWingAsync(TenantA, BranchA, "South", "S");
        await using var context = _fixture.CreateDbContext();
        var repository = new WingRepository(context);

        Assert.True(await repository.UpdateAsync(
            new Wing { WingId = northId, BranchId = BranchA, WingName = "  NORTH ", WingCode = "N" },
            TenantA));

        var nameConflict = await Assert.ThrowsAsync<BusinessRuleException>(
            () => repository.UpdateAsync(
                new Wing { WingId = southId, BranchId = BranchA, WingName = "north", WingCode = "S" },
                TenantA));
        Assert.Equal(StructureDuplicates.WingNameMessage, nameConflict.Message);

        var codeConflict = await Assert.ThrowsAsync<BusinessRuleException>(
            () => repository.UpdateAsync(
                new Wing { WingId = southId, BranchId = BranchA, WingName = "South", WingCode = "N" },
                TenantA));
        Assert.Equal(StructureDuplicates.WingCodeMessage, codeConflict.Message);

        var stored = await context.Wings.AsNoTracking().SingleAsync(wing => wing.WingId == southId);
        Assert.Equal("South", stored.WingName);
        Assert.Equal("S", stored.WingCode);
    }

    [Fact]
    public async Task Wing_deactivate_and_reactivate_report_only_state_changes()
    {
        await _fixture.ResetAndSeedAsync();
        var wingId = await SeedWingAsync(TenantA, BranchA, "North");
        await using var context = _fixture.CreateDbContext();
        var repository = new WingRepository(context);

        Assert.False(await repository.ReactivateAsync(wingId, TenantA));
        Assert.True(await repository.DeactivateAsync(wingId, TenantA));
        Assert.False(await repository.DeactivateAsync(wingId, TenantA));
        Assert.False((await context.Wings.AsNoTracking().SingleAsync(w => w.WingId == wingId)).IsActive);
        Assert.True(await repository.ReactivateAsync(wingId, TenantA));
        Assert.False(await repository.ReactivateAsync(wingId, TenantA));
        Assert.True((await context.Wings.AsNoTracking().SingleAsync(w => w.WingId == wingId)).IsActive);
    }

    [Fact]
    public async Task Wing_counts_only_its_active_floors()
    {
        await _fixture.ResetAndSeedAsync();
        var wingId = await SeedWingAsync(TenantA, BranchA, "North");
        var emptyWingId = await SeedWingAsync(TenantA, BranchA, "Empty");
        await SeedFloorAsync(TenantA, BranchA, wingId, 1);
        await SeedFloorAsync(TenantA, BranchA, wingId, 2);
        await SeedFloorAsync(TenantA, BranchA, wingId, 3, isActive: false);
        await SeedFloorAsync(TenantA, BranchA, null, 1);
        await using var context = _fixture.CreateDbContext();
        var repository = new WingRepository(context);

        Assert.Equal(2, await repository.CountActiveFloorsAsync(wingId, TenantA));
        Assert.Equal(0, await repository.CountActiveFloorsAsync(emptyWingId, TenantA));
        Assert.Equal(0, await repository.CountActiveFloorsAsync(wingId, TenantB));
    }

    [Fact]
    public async Task Wing_repository_is_isolated_across_tenants()
    {
        await _fixture.ResetAndSeedAsync();
        var wingB = await SeedWingAsync(TenantB, BranchB, "Tenant B Wing", "B");
        await SeedFloorAsync(TenantB, BranchB, wingB, 1);
        await using var context = _fixture.CreateDbContext();
        var repository = new WingRepository(context);

        Assert.Null(await repository.GetByIdAsync(wingB, TenantA));
        Assert.Null(await repository.GetByIdAsync(wingB, TenantB));
        Assert.Empty(await repository.ListByBranchAsync(TenantB, BranchB, includeInactive: true));
        Assert.False(await repository.UpdateAsync(
            new Wing { WingId = wingB, BranchId = BranchB, WingName = "Hijacked" }, TenantA));
        Assert.False(await repository.DeactivateAsync(wingB, TenantA));
        Assert.False(await repository.DeactivateAsync(wingB, TenantB));
        Assert.Equal(0, await repository.CountActiveFloorsAsync(wingB, TenantB));
        Assert.False(await repository.NameExistsAsync(
            TenantA, BranchB, WingNameNormalizer.Normalize("Tenant B Wing")));

        var stored = await context.Wings.IgnoreQueryFilters().AsNoTracking()
            .SingleAsync(wing => wing.WingId == wingB);
        Assert.Equal("Tenant B Wing", stored.WingName);
        Assert.True(stored.IsActive);
    }

    // ---------- Floor ----------

    [Fact]
    public async Task Floor_add_get_and_list_by_branch_and_wing()
    {
        await _fixture.ResetAndSeedAsync();
        var wingId = await SeedWingAsync(TenantA, BranchA, "North");
        await using var context = _fixture.CreateDbContext();
        var repository = new FloorRepository(context);

        var inWing = NewFloor(TenantA, BranchA, wingId, 1);
        var noWing = NewFloor(TenantA, BranchA, null, 1);
        var inactive = NewFloor(TenantA, BranchA, null, 2);
        await repository.AddAsync(inWing);
        await repository.AddAsync(noWing);
        await repository.AddAsync(inactive);
        Assert.True(await repository.DeactivateAsync(inactive.FloorId, TenantA));

        Assert.Equal(wingId, (await repository.GetByIdAsync(inWing.FloorId, TenantA))!.WingId);
        Assert.NotNull(await repository.GetByIdAsync(noWing.FloorId, TenantA, BranchA));
        Assert.Null(await repository.GetByIdAsync(noWing.FloorId, TenantA, BranchA + 100_000));

        Assert.Equal(
            new[] { inWing.FloorId, noWing.FloorId }.Order(),
            (await repository.ListByBranchAsync(TenantA, BranchA)).Select(f => f.FloorId).Order());
        Assert.Equal(3, (await repository.ListByBranchAsync(TenantA, BranchA, includeInactive: true)).Count);
        Assert.Equal(
            [inWing.FloorId],
            (await repository.ListByWingAsync(TenantA, BranchA, wingId)).Select(f => f.FloorId));
        Assert.Equal(
            [noWing.FloorId],
            (await repository.ListByWingAsync(TenantA, BranchA, null)).Select(f => f.FloorId));
        Assert.Equal(
            [noWing.FloorId, inactive.FloorId],
            (await repository.ListByWingAsync(TenantA, BranchA, null, includeInactive: true))
                .Select(f => f.FloorId));
    }

    [Fact]
    public async Task Floor_get_by_id_for_update_returns_the_row_in_tenant_only()
    {
        await _fixture.ResetAndSeedAsync();
        var floorId = await SeedFloorAsync(TenantA, BranchA, null, 4);
        await using var context = _fixture.CreateDbContext();
        var repository = new FloorRepository(context);
        await using var transaction = await context.Database.BeginTransactionAsync();

        Assert.Equal(4, (await repository.GetByIdForUpdateAsync(floorId, TenantA))!.FloorNumber);
        Assert.Null(await repository.GetByIdForUpdateAsync(floorId, TenantB));
    }

    [Fact]
    public async Task Floor_number_exists_is_scoped_to_wing_or_no_wing()
    {
        await _fixture.ResetAndSeedAsync();
        var north = await SeedWingAsync(TenantA, BranchA, "North");
        var south = await SeedWingAsync(TenantA, BranchA, "South");
        var northFirst = await SeedFloorAsync(TenantA, BranchA, north, 1);
        await SeedFloorAsync(TenantA, BranchA, null, 2, isActive: false);
        await using var context = _fixture.CreateDbContext();
        var repository = new FloorRepository(context);

        Assert.True(await repository.FloorNumberExistsAsync(TenantA, BranchA, north, 1));
        Assert.False(await repository.FloorNumberExistsAsync(TenantA, BranchA, north, 1, northFirst));
        Assert.False(await repository.FloorNumberExistsAsync(TenantA, BranchA, south, 1));
        Assert.False(await repository.FloorNumberExistsAsync(TenantA, BranchA, null, 1));
        Assert.True(await repository.FloorNumberExistsAsync(TenantA, BranchA, null, 2));
        Assert.False(await repository.FloorNumberExistsAsync(TenantA, BranchA, north, 2));
    }

    [Fact]
    public async Task Same_floor_number_is_allowed_across_wings_no_wing_and_branches()
    {
        await _fixture.ResetAndSeedAsync();
        var north = await SeedWingAsync(TenantA, BranchA, "North");
        var south = await SeedWingAsync(TenantA, BranchA, "South");
        var otherBranch = await SeedBranchAsync(TenantA, "A2");
        await using var context = _fixture.CreateDbContext();
        var repository = new FloorRepository(context);

        await repository.AddAsync(NewFloor(TenantA, BranchA, north, 1));
        await repository.AddAsync(NewFloor(TenantA, BranchA, south, 1));
        await repository.AddAsync(NewFloor(TenantA, BranchA, null, 1));
        await repository.AddAsync(NewFloor(TenantA, otherBranch, null, 1));

        await using var contextB = _fixture.CreateDbContextForTenant(TenantB);
        await new FloorRepository(contextB).AddAsync(NewFloor(TenantB, BranchB, null, 1));

        Assert.Equal(5, await context.Floors.IgnoreQueryFilters().CountAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-3)]
    public async Task Zero_and_negative_floor_numbers_are_stored_and_checked(int floorNumber)
    {
        await _fixture.ResetAndSeedAsync();
        var wingId = await SeedWingAsync(TenantA, BranchA, "North");
        await using var context = _fixture.CreateDbContext();
        var repository = new FloorRepository(context);

        await repository.AddAsync(NewFloor(TenantA, BranchA, wingId, floorNumber));
        await repository.AddAsync(NewFloor(TenantA, BranchA, null, floorNumber));

        Assert.True(await repository.FloorNumberExistsAsync(TenantA, BranchA, wingId, floorNumber));
        Assert.True(await repository.FloorNumberExistsAsync(TenantA, BranchA, null, floorNumber));
        Assert.Equal(
            [floorNumber],
            (await repository.ListByWingAsync(TenantA, BranchA, wingId)).Select(f => f.FloorNumber));
    }

    [Fact]
    public async Task Floor_add_translates_duplicate_number_violations_per_scope()
    {
        await _fixture.ResetAndSeedAsync();
        var wingId = await SeedWingAsync(TenantA, BranchA, "North");
        await SeedFloorAsync(TenantA, BranchA, wingId, 1, isActive: false);
        await SeedFloorAsync(TenantA, BranchA, null, 1);

        await using (var context = _fixture.CreateDbContext())
        {
            var conflict = await Assert.ThrowsAsync<BusinessRuleException>(
                () => new FloorRepository(context).AddAsync(NewFloor(TenantA, BranchA, wingId, 1)));
            Assert.Equal(StructureDuplicates.FloorNumberInWingMessage, conflict.Message);
        }

        await using (var context = _fixture.CreateDbContext())
        {
            var conflict = await Assert.ThrowsAsync<BusinessRuleException>(
                () => new FloorRepository(context).AddAsync(NewFloor(TenantA, BranchA, null, 1)));
            Assert.Equal(StructureDuplicates.FloorNumberWithoutWingMessage, conflict.Message);
        }
    }

    [Fact]
    public async Task Floor_update_translates_violations_and_keeps_wing_scope()
    {
        await _fixture.ResetAndSeedAsync();
        var wingId = await SeedWingAsync(TenantA, BranchA, "North");
        await SeedFloorAsync(TenantA, BranchA, wingId, 1);
        var second = await SeedFloorAsync(TenantA, BranchA, wingId, 2);
        await SeedFloorAsync(TenantA, BranchA, null, 5);
        var noWingSix = await SeedFloorAsync(TenantA, BranchA, null, 6);
        await using var context = _fixture.CreateDbContext();
        var repository = new FloorRepository(context);

        var inWing = await Assert.ThrowsAsync<BusinessRuleException>(
            () => repository.UpdateAsync(
                new Floor { FloorId = second, BranchId = BranchA, WingId = wingId, FloorNumber = 1, FloorName = "x" },
                TenantA));
        Assert.Equal(StructureDuplicates.FloorNumberInWingMessage, inWing.Message);

        var noWing = await Assert.ThrowsAsync<BusinessRuleException>(
            () => repository.UpdateAsync(
                new Floor { FloorId = noWingSix, BranchId = BranchA, WingId = null, FloorNumber = 5, FloorName = "x" },
                TenantA));
        Assert.Equal(StructureDuplicates.FloorNumberWithoutWingMessage, noWing.Message);

        Assert.True(await repository.UpdateAsync(
            new Floor { FloorId = second, BranchId = BranchA, WingId = wingId, FloorNumber = 5, FloorName = "Fifth" },
            TenantA));
        Assert.True(await repository.UpdateAsync(
            new Floor { FloorId = noWingSix, BranchId = BranchA, WingId = null, FloorNumber = 7, FloorName = "Seventh" },
            TenantA));

        // A mismatched wing scope does not update (wing moves are not a repository update).
        Assert.False(await repository.UpdateAsync(
            new Floor { FloorId = second, BranchId = BranchA, WingId = null, FloorNumber = 9, FloorName = "Moved" },
            TenantA));

        var stored = await context.Floors.AsNoTracking().SingleAsync(f => f.FloorId == second);
        Assert.Equal(5, stored.FloorNumber);
        Assert.Equal("Fifth", stored.FloorName);
        Assert.Equal(wingId, stored.WingId);
    }

    [Fact]
    public async Task Floor_deactivate_and_reactivate_report_only_state_changes()
    {
        await _fixture.ResetAndSeedAsync();
        var floorId = await SeedFloorAsync(TenantA, BranchA, null, 1);
        await using var context = _fixture.CreateDbContext();
        var repository = new FloorRepository(context);

        Assert.False(await repository.ReactivateAsync(floorId, TenantA));
        Assert.True(await repository.DeactivateAsync(floorId, TenantA));
        Assert.False(await repository.DeactivateAsync(floorId, TenantA));
        Assert.True(await repository.ReactivateAsync(floorId, TenantA));
        Assert.True((await context.Floors.AsNoTracking().SingleAsync(f => f.FloorId == floorId)).IsActive);
    }

    [Fact]
    public async Task Floor_counts_only_its_active_rooms()
    {
        await _fixture.ResetAndSeedAsync();
        var floorId = await SeedFloorAsync(TenantA, BranchA, null, 1);
        var otherFloorId = await SeedFloorAsync(TenantA, BranchA, null, 2);
        await using (var seed = _fixture.CreateDbContext())
        {
            var existing = await seed.Rooms.SingleAsync(room => room.TenantId == TenantA);
            existing.FloorId = floorId;
            seed.Rooms.AddRange(
                NewRoom(TenantA, BranchA, floorId, "A-102", isActive: true),
                NewRoom(TenantA, BranchA, floorId, "A-103", isActive: true),
                NewRoom(TenantA, BranchA, null, "A-104", isActive: true));
            await seed.SaveChangesAsync();
            await seed.Rooms
                .Where(room => room.RoomNumber == "A-103")
                .ExecuteUpdateAsync(setters => setters.SetProperty(room => room.IsActive, false));
        }

        await using var context = _fixture.CreateDbContext();
        var repository = new FloorRepository(context);

        Assert.Equal(2, await repository.CountActiveRoomsAsync(floorId, TenantA));
        Assert.Equal(0, await repository.CountActiveRoomsAsync(otherFloorId, TenantA));
        Assert.Equal(0, await repository.CountActiveRoomsAsync(floorId, TenantB));
    }

    [Fact]
    public async Task Floor_repository_is_isolated_across_tenants()
    {
        await _fixture.ResetAndSeedAsync();
        var wingB = await SeedWingAsync(TenantB, BranchB, "Tenant B Wing");
        var floorB = await SeedFloorAsync(TenantB, BranchB, wingB, 1);
        await using var context = _fixture.CreateDbContext();
        var repository = new FloorRepository(context);

        Assert.Null(await repository.GetByIdAsync(floorB, TenantA));
        Assert.Null(await repository.GetByIdAsync(floorB, TenantB));
        Assert.Empty(await repository.ListByBranchAsync(TenantB, BranchB, includeInactive: true));
        Assert.Empty(await repository.ListByWingAsync(TenantB, BranchB, wingB, includeInactive: true));
        Assert.False(await repository.UpdateAsync(
            new Floor { FloorId = floorB, BranchId = BranchB, WingId = wingB, FloorNumber = 9, FloorName = "x" },
            TenantA));
        Assert.False(await repository.DeactivateAsync(floorB, TenantA));
        Assert.False(await repository.DeactivateAsync(floorB, TenantB));
        Assert.False(await repository.FloorNumberExistsAsync(TenantA, BranchB, wingB, 1));

        var stored = await context.Floors.IgnoreQueryFilters().AsNoTracking()
            .SingleAsync(floor => floor.FloorId == floorB);
        Assert.Equal(1, stored.FloorNumber);
        Assert.True(stored.IsActive);
    }

    // ---------- helpers ----------

    private static Wing NewWing(
        long tenantId,
        long branchId,
        string name,
        string? code = null) =>
        new()
        {
            TenantId = tenantId,
            BranchId = branchId,
            WingName = name,
            WingCode = code,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

    private static Floor NewFloor(
        long tenantId,
        long branchId,
        long? wingId,
        int number) =>
        new()
        {
            TenantId = tenantId,
            BranchId = branchId,
            WingId = wingId,
            FloorNumber = number,
            FloorName = $"Floor {number}",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

    private static Room NewRoom(
        long tenantId,
        long branchId,
        long? floorId,
        string number,
        bool isActive) =>
        new()
        {
            TenantId = tenantId,
            BranchId = branchId,
            FloorId = floorId,
            RoomNumber = number,
            Capacity = 2,
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow
        };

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

    private async Task<long> SeedWingAsync(
        long tenantId,
        long branchId,
        string name,
        string? code = null,
        bool isActive = true)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var wing = NewWing(tenantId, branchId, name, code);
        context.Wings.Add(wing);
        await context.SaveChangesAsync();
        if (!isActive)
        {
            // IsActive has a database default of true; EF sends no value for false.
            await context.Wings
                .Where(x => x.WingId == wing.WingId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsActive, false));
        }

        return wing.WingId;
    }

    private async Task<long> SeedFloorAsync(
        long tenantId,
        long branchId,
        long? wingId,
        int number,
        bool isActive = true)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var floor = NewFloor(tenantId, branchId, wingId, number);
        context.Floors.Add(floor);
        await context.SaveChangesAsync();
        if (!isActive)
        {
            await context.Floors
                .Where(x => x.FloorId == floor.FloorId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsActive, false));
        }

        return floor.FloorId;
    }
}
