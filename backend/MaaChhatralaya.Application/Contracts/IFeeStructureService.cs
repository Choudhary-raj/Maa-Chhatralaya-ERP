using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IFeeStructureService
{
    Task CreateAsync(
        string name,
        decimal hostelFee,
        decimal messFee,
        decimal securityFee);

    Task<FeeStructure?> GetByIdAsync(
        long id);

    Task<List<FeeStructure>> GetAllAsync();

    Task UpdateAsync(
        FeeStructure structure);

    Task DeactivateAsync(
        FeeStructure structure);
}