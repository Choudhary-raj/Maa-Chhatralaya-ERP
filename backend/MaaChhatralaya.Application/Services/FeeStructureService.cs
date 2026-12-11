using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class FeeStructureService
    : IFeeStructureService
{
    private readonly IFeeStructureRepository _repository;
    private readonly ICurrentUserService _currentUserService;

    public FeeStructureService(
        IFeeStructureRepository repository,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _currentUserService = currentUserService;
    }

    public async Task CreateAsync(
        string name,
        decimal hostelFee,
        decimal messFee,
        decimal securityFee)
    {
        var tenantId = GetTenantId();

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
    long id)
{
    return await _repository
        .GetByIdAsync(
            id,
            GetTenantId());
}

public async Task<List<FeeStructure>> GetAllAsync()
{
    return await _repository
        .GetAllAsync(
            GetTenantId());
}

public async Task UpdateAsync(
    FeeStructure structure)
{
    if (structure.TenantId != GetTenantId())
    {
        throw new NotFoundException(
            "Fee structure not found.");
    }

    await _repository
        .UpdateAsync(structure);

    await _repository
        .SaveChangesAsync();
}

public async Task DeactivateAsync(
    FeeStructure structure)
{
    if (structure.TenantId != GetTenantId())
    {
        throw new NotFoundException(
            "Fee structure not found.");
    }

    await _repository
        .DeactivateAsync(structure);

    await _repository
        .SaveChangesAsync();
}

    private long GetTenantId()
    {
        var tenantId = _currentUserService.TenantId;

        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        return tenantId;
    }
}