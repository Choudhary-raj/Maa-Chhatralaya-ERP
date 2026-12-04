using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class TenantService : ITenantService
{
    private readonly ITenantRepository _tenantRepository;

    public TenantService(
        ITenantRepository tenantRepository)
    {
        _tenantRepository = tenantRepository;
    }

    public async Task<Tenant?> GetByIdAsync(long tenantId)
    {
        return await _tenantRepository
            .GetByIdAsync(tenantId);
    }

    public async Task<IEnumerable<Tenant>> GetAllAsync()
    {
        return await _tenantRepository
            .GetAllAsync();
    }

    public async Task CreateAsync(Tenant tenant)
    {
        await _tenantRepository
            .AddAsync(tenant);
    }
}