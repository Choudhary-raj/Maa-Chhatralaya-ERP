using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface ITenantService
{
    Task<Tenant?> GetByIdAsync(long tenantId);

    Task<IEnumerable<Tenant>> GetAllAsync();

    Task CreateAsync(Tenant tenant);
}