using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class FeeStructureService
    : IFeeStructureService
{
    private readonly IFeeStructureRepository _repository;

    public FeeStructureService(
        IFeeStructureRepository repository)
    {
        _repository = repository;
    }

    public async Task CreateAsync(
        long tenantId,
        string name,
        decimal hostelFee,
        decimal messFee,
        decimal securityFee)
    {
        var structure =
            new FeeStructure
            {
                TenantId = tenantId,
                Name = name,
                HostelFee = hostelFee,
                MessFee = messFee,
                SecurityFee = securityFee,
                IsActive = true
            };

        await _repository.AddAsync(
            structure);

        await _repository.SaveChangesAsync();
    }

public async Task<FeeStructure?> GetByIdAsync(
    long id,
    long tenantId)
{
    return await _repository
        .GetByIdAsync(
            id,
            tenantId);
}

public async Task<List<FeeStructure>> GetAllAsync(
    long tenantId)
{
    return await _repository
        .GetAllAsync(
            tenantId);
}

public async Task UpdateAsync(
    FeeStructure structure)
{
    await _repository
        .UpdateAsync(structure);

    await _repository
        .SaveChangesAsync();
}

public async Task DeactivateAsync(
    FeeStructure structure)
{
    await _repository
        .DeactivateAsync(structure);

    await _repository
        .SaveChangesAsync();
}

}