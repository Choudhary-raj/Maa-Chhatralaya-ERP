using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface ITenantRepository
{
    Task<Tenant?> GetByIdAsync(long tenantId);

    Task<IEnumerable<Tenant>> GetAllAsync();

    Task<List<long>> GetActiveTenantIdsAsync();

    Task AddAsync(Tenant tenant);
}