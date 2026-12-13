using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class StaffRepository : IStaffRepository
{
    private readonly HostelDbContext _context;

    public StaffRepository(HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Staff staff)
    {
        await _context.Staff.AddAsync(staff);
        await _context.SaveChangesAsync();
    }

    public Task<List<Staff>> GetAllAsync(long tenantId)
    {
        return _context.Staff
            .AsNoTracking()
            .Where(staff => staff.TenantId == tenantId)
            .ToListAsync();
    }
}
