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
        long studentId)
    {
        return await _context.BedAllocations
            .FirstOrDefaultAsync(x =>
                x.StudentId == studentId &&
                x.IsActive);
    }

    public async Task<BedAllocation?> GetActiveByBedIdAsync(
        long bedId)
    {
        return await _context.BedAllocations
            .FirstOrDefaultAsync(x =>
                x.BedId == bedId &&
                x.IsActive);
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
    long allocationId)
{
    return await _context.BedAllocations
        .FirstOrDefaultAsync(
            x => x.AllocationId == allocationId
);
}

public Task UpdateAsync(
    BedAllocation allocation)
{
    _context.BedAllocations.Update(allocation);

    return Task.CompletedTask;
}
}