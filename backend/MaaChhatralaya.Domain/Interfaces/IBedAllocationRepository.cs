using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IBedAllocationRepository
{
    Task<BedAllocation?> GetActiveByStudentIdAsync(
        long studentId);

    Task<BedAllocation?> GetActiveByBedIdAsync(
        long bedId);

    Task<BedAllocation?> GetByIdAsync(
        long allocationId);

    Task AddAsync(
        BedAllocation allocation);

    Task UpdateAsync(
        BedAllocation allocation);

    Task SaveChangesAsync();
}