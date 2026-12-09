using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IFeeTransactionRepository
{
    Task AddAsync(
        FeeTransaction transaction);

    Task<List<FeeTransaction>>
        GetByStudentIdAsync(
            long studentId,
            long tenantId);

    Task SaveChangesAsync();
}