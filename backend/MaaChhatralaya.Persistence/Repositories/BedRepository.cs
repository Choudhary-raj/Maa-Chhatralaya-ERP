using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class BedRepository : IBedRepository
{
    private readonly HostelDbContext _context;

    public BedRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Bed bed)
    {
        await _context.Beds.AddAsync(bed);
    }

    public async Task<Bed?> GetByIdAsync(
        long bedId,
        long tenantId)
    {
        return await _context.Beds
            .FirstOrDefaultAsync(
                x =>
                    x.BedId == bedId &&
                    x.TenantId == tenantId);
    }

    public Task<Bed?> GetByIdForUpdateAsync(
        long bedId,
        long tenantId)
    {
        return _context.Beds
            .FromSqlInterpolated(
                $"SELECT * FROM \"Beds\" WHERE \"BedId\" = {bedId} AND \"TenantId\" = {tenantId} FOR UPDATE")
            .SingleOrDefaultAsync();
    }

    public async Task<List<Bed>> GetByRoomAsync(
        long roomId,
        long tenantId)
    {
        return await _context.Beds
            .Where(x =>
                x.RoomId == roomId &&
                x.TenantId == tenantId)
            .ToListAsync();
    }

public Task DeactivateAsync(Bed bed)
{
    bed.IsActive = false;

    _context.Entry(bed).Property(item => item.IsActive).IsModified = true;

    return Task.CompletedTask;
}

public async Task<List<Bed>> GetAllAsync(
    long tenantId)
{
    return await _context.Beds
        .Where(x => x.TenantId == tenantId)
        .OrderBy(x => x.BedId)
        .ToListAsync();
}

public async Task<bool> UpdateOccupancyAsync(
    long bedId,
    long tenantId,
    bool isOccupied)
{
    var bed = await _context.Beds
        .FirstOrDefaultAsync(x =>
            x.BedId == bedId &&
            x.TenantId == tenantId);

    if (bed is null)
    {
        return false;
    }

    bed.IsOccupied = isOccupied;
    return true;
}

    public Task UpdateAsync(Bed bed)
    {
        _context.Entry(bed).Property(item => item.BedNumber).IsModified = true;

        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync()
    {
        await BedAllocationConflicts.SaveAsync(_context);
    }
}