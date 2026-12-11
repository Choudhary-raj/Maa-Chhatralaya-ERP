using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IFeeStructureRepository
{
    Task AddAsync(
        FeeStructure structure);

    Task<FeeStructure?> GetActiveAsync(
        long tenantId);

    Task SaveChangesAsync();

Task<FeeStructure?> GetByIdAsync(
    long id,
    long tenantId);

Task<List<FeeStructure>> GetAllAsync(
    long tenantId);

Task UpdateAsync(
    FeeStructure structure);

Task DeactivateAsync(
    FeeStructure structure);

}