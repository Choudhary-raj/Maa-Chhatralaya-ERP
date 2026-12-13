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

    public async Task AddAsync(Tenant tenant)
    {
        await _context.Tenants.AddAsync(tenant);
        await _context.SaveChangesAsync();
    }
}