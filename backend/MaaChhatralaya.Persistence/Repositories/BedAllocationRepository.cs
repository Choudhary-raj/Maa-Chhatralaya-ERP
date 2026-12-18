using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public class BedAllocationRepository
    : IBedAllocationRepository
{
    private readonly HostelDbContext _context;

    public BedAllocationRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task<BedAllocation?> GetActiveByStudentIdAsync(
        long studentId,
        long tenantId)
    {
        return await _context.BedAllocations
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.StudentId == studentId &&
                x.TenantId == tenantId &&
                x.IsActive);
    }

    public async Task<BedAllocation?> GetActiveByBedIdAsync(
        long bedId,
        long tenantId)
    {
        return await _context.BedAllocations
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.BedId == bedId &&
                x.TenantId == tenantId &&
                x.IsActive);
    }

    public Task<BedAllocation?> GetActiveForUpdateAsync(
        long allocationId,
        long studentId,
        long tenantId)
    {
        return _context.BedAllocations
            .FromSqlInterpolated(
                $"SELECT * FROM \"BedAllocations\" WHERE \"AllocationId\" = {allocationId} AND \"StudentId\" = {studentId} AND \"TenantId\" = {tenantId} AND \"IsActive\" = TRUE FOR UPDATE")
            .SingleOrDefaultAsync();
    }

    public Task<bool> HasOtherActiveByBedIdAsync(
        long bedId,
        long allocationId,
        long tenantId)
    {
        return _context.BedAllocations.AnyAsync(item =>
            item.BedId == bedId &&
            item.AllocationId != allocationId &&
            item.TenantId == tenantId &&
            item.IsActive);
    }

    public Task<bool> HasOtherActiveByStudentIdAsync(
        long studentId,
        long allocationId,
        long tenantId)
    {
        return _context.BedAllocations.AnyAsync(item =>
            item.StudentId == studentId &&
            item.AllocationId != allocationId &&
            item.TenantId == tenantId &&
            item.IsActive);
    }

    public async Task AddAsync(
        BedAllocation allocation)
    {
        await _context.BedAllocations.AddAsync(allocation);
    }

    public async Task<List<(BedAllocation Allocation, Bed? Bed, Room? Room, Branch? Branch)>>
        GetHistoryByStudentIdAsync(long studentId, long tenantId)
    {
        var rows = await (
            from allocation in _context.BedAllocations
            where allocation.StudentId == studentId && allocation.TenantId == tenantId
            join bed in _context.Beds.Where(item => item.TenantId == tenantId)
                on allocation.BedId equals bed.BedId into beds
            from bed in beds.DefaultIfEmpty()
            join room in _context.Rooms.Where(item => item.TenantId == tenantId)
                on bed.RoomId equals room.RoomId into rooms
            from room in rooms.DefaultIfEmpty()
            join branch in _context.Branches.Where(item => item.TenantId == tenantId)
                on room.BranchId equals branch.BranchId into branches
            from branch in branches.DefaultIfEmpty()
            orderby allocation.AllocatedDate, allocation.AllocationId
            select new { Allocation = allocation, Bed = bed, Room = room, Branch = branch })
            .AsNoTracking()
            .ToListAsync();

        var history = new List<(BedAllocation Allocation, Bed? Bed, Room? Room, Branch? Branch)>();
        foreach (var row in rows)
        {
            history.Add((row.Allocation, row.Bed, row.Room, row.Branch));
        }
        return history;
    }

    public async Task SaveChangesAsync()
    {
        await BedAllocationConflicts.SaveAsync(_context);
    }
    public async Task<BedAllocation?> GetByIdAsync(
        long allocationId,
        long tenantId)
{
    return await _context.BedAllocations
        .FirstOrDefaultAsync(
                x => x.AllocationId == allocationId &&
                     x.TenantId == tenantId
);
}

    public async Task<bool> UpdateAsync(
        BedAllocation allocation,
        long tenantId)
{
        var existingAllocation =
            await _context.BedAllocations
                .FirstOrDefaultAsync(
                    x => x.AllocationId == allocation.AllocationId &&
                         x.TenantId == tenantId);

        if (existingAllocation is null)
        {
            return false;
        }

        existingAllocation.ReleasedDate =
            allocation.ReleasedDate;
        existingAllocation.IsActive =
            allocation.IsActive;

        return true;
}
}