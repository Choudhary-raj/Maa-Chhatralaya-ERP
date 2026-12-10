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

    public async Task AddAsync(
        BedAllocation allocation)
    {
        await _context.BedAllocations.AddAsync(allocation);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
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