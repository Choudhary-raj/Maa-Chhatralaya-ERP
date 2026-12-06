using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IFeeStructureRepository
{
    Task AddAsync(
        FeeStructure structure);

    Task<FeeStructure?> GetActiveAsync();

    Task SaveChangesAsync();
}