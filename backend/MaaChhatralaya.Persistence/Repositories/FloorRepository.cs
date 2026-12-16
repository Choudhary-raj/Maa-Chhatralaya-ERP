using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public class FloorRepository : IFloorRepository
{
    internal const string NumberInWingIndex =
        "UX_Floors_TenantId_BranchId_WingId_FloorNumber";

    internal const string NumberWithoutWingIndex =
        "UX_Floors_TenantId_BranchId_FloorNumber_NoWing";

    private readonly HostelDbContext _context;

    public FloorRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Floor floor)
    {
        await _context.Floors
            .AddAsync(floor);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (TranslateConflict(exception) is { } conflict)
        {
            throw conflict;
        }
    }

    public Task<Floor?> GetByIdAsync(
        long floorId,
        long tenantId,
        long? branchId = null)
    {
        var query = _context.Floors
            .AsNoTracking()
            .Where(floor =>
                floor.FloorId == floorId &&
                floor.TenantId == tenantId);

        if (branchId.HasValue)
        {
            query = query.Where(floor =>
                floor.BranchId == branchId.Value);
        }

        return query.FirstOrDefaultAsync();
    }

    public Task<Floor?> GetByIdForUpdateAsync(
        long floorId,
        long tenantId)
    {
        return _context.Floors
            .FromSqlInterpolated(
                $"SELECT * FROM \"Floors\" WHERE \"FloorId\" = {floorId} AND \"TenantId\" = {tenantId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync();
    }

    public Task<List<Floor>> ListByBranchAsync(
        long tenantId,
        long branchId,
        bool includeInactive = false)
    {
        var query = _context.Floors
            .Where(floor =>
                floor.TenantId == tenantId &&
                floor.BranchId == branchId);

        return Ordered(query, includeInactive);
    }

    public Task<List<Floor>> ListByWingAsync(
        long tenantId,
        long branchId,
        long? wingId,
        bool includeInactive = false)
    {
        var query = _context.Floors
            .Where(floor =>
                floor.TenantId == tenantId &&
                floor.BranchId == branchId);

        query = wingId.HasValue
            ? query.Where(floor => floor.WingId == wingId.Value)
            : query.Where(floor => floor.WingId == null);

        return Ordered(query, includeInactive);
    }

    public Task<bool> FloorNumberExistsAsync(
        long tenantId,
        long branchId,
        long? wingId,
        int floorNumber,
        long? excludingFloorId = null)
    {
        var query = _context.Floors
            .IgnoreQueryFilters()
            .Where(floor =>
                floor.TenantId == tenantId &&
                floor.BranchId == branchId &&
                floor.FloorNumber == floorNumber);

        query = wingId.HasValue
            ? query.Where(floor => floor.WingId == wingId.Value)
            : query.Where(floor => floor.WingId == null);

        if (excludingFloorId.HasValue)
        {
            query = query.Where(floor =>
                floor.FloorId != excludingFloorId.Value);
        }

        return query.AnyAsync();
    }

    public async Task<bool> UpdateAsync(
        Floor floor,
        long tenantId)
    {
        try
        {
            var updated = await _context.Floors
                .Where(x => x.FloorId == floor.FloorId &&
                            x.TenantId == tenantId &&
                            x.BranchId == floor.BranchId &&
                            x.WingId == floor.WingId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.FloorNumber, floor.FloorNumber)
                    .SetProperty(x => x.FloorName, floor.FloorName));

            return updated > 0;
        }
        catch (Exception exception)
            when (TranslateConflict(exception) is { } conflict)
        {
            throw conflict;
        }
    }

    public async Task<bool> DeactivateAsync(
        long floorId,
        long tenantId)
    {
        var updated = await _context.Floors
            .Where(x => x.FloorId == floorId &&
                        x.TenantId == tenantId &&
                        x.IsActive)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsActive, false));

        return updated > 0;
    }

    public async Task<bool> ReactivateAsync(
        long floorId,
        long tenantId)
    {
        var updated = await _context.Floors
            .Where(x => x.FloorId == floorId &&
                        x.TenantId == tenantId &&
                        !x.IsActive)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsActive, true));

        return updated > 0;
    }

    public Task<int> CountActiveRoomsAsync(
        long floorId,
        long tenantId)
    {
        return _context.Rooms
            .CountAsync(room =>
                room.TenantId == tenantId &&
                room.FloorId == floorId &&
                room.IsActive);
    }

    public Task<int> CountActiveByBranchAsync(
        long branchId,
        long tenantId)
    {
        return _context.Floors
            .CountAsync(floor =>
                floor.TenantId == tenantId &&
                floor.BranchId == branchId &&
                floor.IsActive);
    }

    private static Task<List<Floor>> Ordered(
        IQueryable<Floor> query,
        bool includeInactive)
    {
        if (!includeInactive)
        {
            query = query.Where(floor => floor.IsActive);
        }

        return query
            .OrderBy(floor => floor.WingId)
            .ThenBy(floor => floor.FloorNumber)
            .ThenBy(floor => floor.FloorId)
            .ToListAsync();
    }

    private static Exception? TranslateConflict(Exception exception) =>
        UniqueViolation.GetConstraintName(exception) switch
        {
            NumberInWingIndex => StructureDuplicates.FloorNumberInWing(),
            NumberWithoutWingIndex => StructureDuplicates.FloorNumberWithoutWing(),
            _ => null
        };
}
