using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Domain.ReadModels;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class RoomRepository : IRoomRepository
{
    private readonly HostelDbContext _context;

    public RoomRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Room room)
    {
        await _context.Rooms
            .AddAsync(room);

        await _context.SaveChangesAsync();
    }

    public async Task<Room?> GetByIdAsync(
        long roomId,
        long tenantId)
    {
        return await _context.Rooms
            .FirstOrDefaultAsync(
                x =>
                    x.RoomId == roomId &&
                    x.TenantId == tenantId);
    }

    public async Task<List<Room>> GetByBranchAsync(
        long branchId,
        long tenantId,
        long? floorId = null,
        long? wingId = null)
    {
        var query = _context.Rooms
            .Where(x =>
                x.BranchId == branchId &&
                x.TenantId == tenantId);

        if (floorId.HasValue)
        {
            query = query.Where(room => room.FloorId == floorId.Value);
        }

        if (wingId.HasValue)
        {
            query = query.Where(room =>
                room.FloorId.HasValue &&
                _context.Floors.Any(floor =>
                    floor.TenantId == tenantId &&
                    floor.BranchId == branchId &&
                    floor.FloorId == room.FloorId.Value &&
                    floor.WingId == wingId.Value));
        }

        return await query.ToListAsync();
    }

    public async Task<List<Room>> GetAllAsync(long tenantId)
    {
        return await _context.Rooms
            .Where(room => room.TenantId == tenantId)
            .OrderBy(room => room.RoomId)
            .ToListAsync();
    }

    public Task<RoomStructureView?> GetStructureByIdAsync(
        long roomId,
        long tenantId)
    {
        return WithStructure(_context.Rooms
                .Where(room =>
                    room.RoomId == roomId &&
                    room.TenantId == tenantId))
            .FirstOrDefaultAsync();
    }

    public Task<List<RoomStructureView>> GetStructureByBranchAsync(
        long branchId,
        long tenantId,
        long? floorId = null,
        long? wingId = null)
    {
        var rooms = _context.Rooms
            .Where(room =>
                room.BranchId == branchId &&
                room.TenantId == tenantId);

        if (floorId.HasValue)
        {
            rooms = rooms.Where(room => room.FloorId == floorId.Value);
        }

        if (wingId.HasValue)
        {
            rooms = rooms.Where(room =>
                room.FloorId.HasValue &&
                _context.Floors.Any(floor =>
                    floor.TenantId == tenantId &&
                    floor.BranchId == branchId &&
                    floor.FloorId == room.FloorId.Value &&
                    floor.WingId == wingId.Value));
        }

        return WithStructure(rooms).ToListAsync();
    }

    public Task<List<RoomStructureView>> GetAllWithStructureAsync(long tenantId) =>
        // Ordered before the projection: EF cannot translate an ordering on a
        // member of the constructor-built RoomStructureView.
        WithStructure(_context.Rooms
                .Where(room => room.TenantId == tenantId)
                .OrderBy(room => room.RoomId))
            .ToListAsync();

    public async Task<bool> AssignFloorAsync(
        long roomId,
        long tenantId,
        long? floorId)
    {
        var updated = await _context.Rooms
            .Where(room =>
                room.RoomId == roomId &&
                room.TenantId == tenantId)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(room => room.FloorId, floorId));

        return updated > 0;
    }

    public async Task UpdateAsync(Room room)
    {
        _context.Rooms.Update(room);

        await _context.SaveChangesAsync();
    }

    public async Task DeactivateAsync(Room room)
    {
        room.IsActive = false;

        _context.Rooms.Update(room);

        await _context.SaveChangesAsync();
    }

    private IQueryable<RoomStructureView> WithStructure(IQueryable<Room> rooms) =>
        from room in rooms
        join floor in _context.Floors
            on new { room.TenantId, room.BranchId, room.FloorId }
            equals new
            {
                floor.TenantId,
                floor.BranchId,
                FloorId = (long?)floor.FloorId
            } into floorJoin
        from floor in floorJoin.DefaultIfEmpty()
        join wing in _context.Wings
            on new
            {
                room.TenantId,
                room.BranchId,
                WingId = floor == null ? (long?)null : floor.WingId
            }
            equals new
            {
                wing.TenantId,
                wing.BranchId,
                WingId = (long?)wing.WingId
            } into wingJoin
        from wing in wingJoin.DefaultIfEmpty()
        select new RoomStructureView(
            room,
            floor == null ? null : floor.FloorName,
            floor == null ? null : floor.WingId,
            wing == null ? null : wing.WingName);

}
