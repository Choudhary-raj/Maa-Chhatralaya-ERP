using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class HostelRepository : IHostelRepository
{
    private readonly HostelDbContext _context;

    public HostelRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Hostel hostel)
    {
        await _context.Hostels
            .AddAsync(hostel);

        await _context.SaveChangesAsync();
    }

    public async Task<List<Hostel>> GetAllAsync(long tenantId)
    {
        return await _context.Hostels
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.HostelId)
            .ToListAsync();
    }

    public async Task<Hostel?> GetByIdAsync(
        long hostelId,
        long tenantId)
    {
        return await _context.Hostels
            .FirstOrDefaultAsync(
                x => x.HostelId == hostelId &&
                     x.TenantId == tenantId);
    }

    public async Task<bool> UpdateAsync(
        Hostel hostel,
        long tenantId)
    {
        var updated = await _context.Hostels
            .Where(x => x.HostelId == hostel.HostelId &&
                        x.TenantId == tenantId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.HostelName, hostel.HostelName)
                .SetProperty(x => x.HostelCode, hostel.HostelCode)
                .SetProperty(x => x.Address, hostel.Address));

        return updated > 0;
    }

    public async Task<bool> DeactivateAsync(
        long hostelId,
        long tenantId)
    {
        var updated = await _context.Hostels
            .Where(x => x.HostelId == hostelId &&
                        x.TenantId == tenantId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsActive, false));

        return updated > 0;
    }
}
