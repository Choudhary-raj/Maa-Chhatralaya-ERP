using Microsoft.EntityFrameworkCore;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class TenantRepository : ITenantRepository
{
    private readonly HostelDbContext _context;

    public TenantRepository(HostelDbContext context)
    {
        _context = context;
    }

    public async Task<Tenant?> GetByIdAsync(long tenantId)
    {
        return await _context.Tenants
            .FirstOrDefaultAsync(x => x.TenantId == tenantId);
    }

    public async Task<IEnumerable<Tenant>> GetAllAsync()
    {
        return await _context.Tenants.ToListAsync();
    }

    public async Task<List<long>> GetActiveTenantIdsAsync()
    {
        return await _context.Tenants
            .Where(tenant => tenant.IsActive)
            .OrderBy(tenant => tenant.TenantId)
            .Select(tenant => tenant.TenantId)
            .ToListAsync();
    }

    // Not FOR UPDATE: a sign-in holds its user row while inserting a session that references the
    // tenant, and would deadlock with a replacement that then locks that user.
    public async Task<bool> LockForPrimaryAdminAsync(long tenantId) =>
        await _context.Tenants
            .FromSqlInterpolated(
                $"SELECT * FROM tenants WHERE \"TenantId\" = {tenantId} FOR NO KEY UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync() is not null;

    // Only the two designation actions: nothing else from a tenant's audit trail leaves this query.
    // The caller is SUPER_ADMIN asking about another tenant, so the tenant filter is stated explicitly.
    public Task<List<AuditLog>> GetPrimaryAdminAuditAsync(long tenantId) =>
        _context.AuditLogs.IgnoreQueryFilters().AsNoTracking()
            .Where(log => log.TenantId == tenantId && log.ModuleName == "Tenant" &&
                log.EntityName == "Tenant" && log.EntityId == tenantId &&
                (log.ActionName == "DesignatePrimaryAdmin" || log.ActionName == "ReplacePrimaryAdmin"))
            .OrderByDescending(log => log.AuditLogId)
            .Take(100)
            .ToListAsync();

    public Task<long?> GetPrimaryAdminUserIdAsync(long tenantId) =>
        _context.Tenants.AsNoTracking()
            .Where(tenant => tenant.TenantId == tenantId)
            .Select(tenant => tenant.PrimaryAdminUserId)
            .SingleOrDefaultAsync();

    public async Task SetPrimaryAdminUserIdAsync(long tenantId, long userId, DateTime nowUtc) =>
        await _context.Tenants
            .Where(tenant => tenant.TenantId == tenantId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(tenant => tenant.PrimaryAdminUserId, userId)
                .SetProperty(tenant => tenant.UpdatedAt, nowUtc));

    public async Task AddAsync(Tenant tenant)
    {
        await _context.Tenants.AddAsync(tenant);
        await _context.SaveChangesAsync();
    }
}