using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IFeeTransactionRepository
{
    Task AddAsync(
        FeeTransaction transaction);

    Task AddAllocationsAsync(IEnumerable<PaymentAllocation> allocations);

    Task<Dictionary<long, decimal>> GetAllocatedAmountsByStudentAsync(
        long studentId, long tenantId);

    Task<List<FeeTransaction>>
        GetByStudentIdAsync(
            long studentId,
            long tenantId);

    Task SaveChangesAsync();
}