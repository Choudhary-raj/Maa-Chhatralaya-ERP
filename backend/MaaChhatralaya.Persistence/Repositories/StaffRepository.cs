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

    public Task<List<Staff>> GetAllAsync(long tenantId, long? branchId, bool? isActive)
    {
        return _context.Staff
            .AsNoTracking()
            .Where(staff => staff.TenantId == tenantId &&
                (!branchId.HasValue || staff.BranchId == branchId) &&
                (!isActive.HasValue || staff.IsActive == isActive))
            .ToListAsync();
    }

    public Task<Staff?> GetByIdAsync(long staffId, long tenantId)
    {
        return _context.Staff.AsNoTracking().FirstOrDefaultAsync(staff =>
            staff.Id == staffId && staff.TenantId == tenantId);
    }

    public async Task<bool> UpdateAsync(
        long staffId, long tenantId, string fullName, long? branchId)
    {
        var updated = await _context.Staff
            .Where(staff => staff.Id == staffId && staff.TenantId == tenantId &&
                (staff.IsActive || branchId == null || staff.BranchId == branchId))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(staff => staff.FullName, fullName)
                .SetProperty(staff => staff.BranchId, branchId));
        return updated > 0;
    }

    public async Task<bool> DeactivateAsync(long staffId, long tenantId)
    {
        var updated = await _context.Staff
            .Where(staff => staff.Id == staffId && staff.TenantId == tenantId &&
                staff.IsActive)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(staff => staff.IsActive, false));
        return updated > 0;
    }
}
