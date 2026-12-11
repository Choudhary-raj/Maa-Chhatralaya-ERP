using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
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
        long tenantId)
    {
        return await _context.Rooms
            .Where(x =>
                x.BranchId == branchId &&
                x.TenantId == tenantId)
            .ToListAsync();
    }

    public async Task<List<Room>> GetAllAsync(
    long tenantId)
{
    return await _context.Rooms
        .Where(x => x.TenantId == tenantId)
        .OrderBy(x => x.RoomId)
        .ToListAsync();
}

public async Task UpdateAsync(
    Room room)
{
    _context.Rooms.Update(room);

    await _context.SaveChangesAsync();
}

public async Task DeactivateAsync(
    Room room)
{
    room.IsActive = false;

    _context.Rooms.Update(room);

    await _context.SaveChangesAsync();
}

}
