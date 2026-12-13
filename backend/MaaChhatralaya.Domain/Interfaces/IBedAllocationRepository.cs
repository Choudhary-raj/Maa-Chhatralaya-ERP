using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IBedAllocationRepository
{
    Task<BedAllocation?> GetActiveByStudentIdAsync(
        long studentId,
        long tenantId);

    Task<BedAllocation?> GetActiveByBedIdAsync(
        long bedId,
        long tenantId);

    Task<BedAllocation?> GetByIdAsync(
        long allocationId,
        long tenantId);

    Task<List<(BedAllocation Allocation, Bed? Bed, Room? Room, Branch? Branch)>>
        GetHistoryByStudentIdAsync(long studentId, long tenantId);

    Task<BedAllocation?> GetActiveForUpdateAsync(
        long allocationId,
        long studentId,
        long tenantId);

    Task<bool> HasOtherActiveByBedIdAsync(
        long bedId,
        long allocationId,
        long tenantId);

    Task<bool> HasOtherActiveByStudentIdAsync(
        long studentId,
        long allocationId,
        long tenantId);

    Task AddAsync(
        BedAllocation allocation);

    Task<bool> UpdateAsync(
        BedAllocation allocation,
        long tenantId);

    Task SaveChangesAsync();
}