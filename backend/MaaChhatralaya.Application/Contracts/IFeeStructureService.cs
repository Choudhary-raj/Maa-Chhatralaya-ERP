using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IFeeStructureService
{
    Task CreateAsync(
        long tenantId,
        string name,
        decimal hostelFee,
        decimal messFee,
        decimal securityFee);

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