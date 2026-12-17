using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface ITenantRepository
{
    Task<Tenant?> GetByIdAsync(long tenantId);

    Task<IEnumerable<Tenant>> GetAllAsync();

    Task<List<long>> GetActiveTenantIdsAsync();

    Task AddAsync(Tenant tenant);

    /// <summary>
    /// Locks the tenant row against role changes and other designations until the transaction ends,
    /// while still letting sign-ins reference the tenant. False when there is no such tenant.
    /// </summary>
    Task<bool> LockForPrimaryAdminAsync(long tenantId);

    Task<List<AuditLog>> GetPrimaryAdminAuditAsync(long tenantId);

    Task<long?> GetPrimaryAdminUserIdAsync(long tenantId);

    Task SetPrimaryAdminUserIdAsync(long tenantId, long userId, DateTime nowUtc);
}