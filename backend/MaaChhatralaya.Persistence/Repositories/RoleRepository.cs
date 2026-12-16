using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class RoleRepository : IRoleRepository
{
    private readonly HostelDbContext _context;

    public RoleRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<SystemRole>>
        GetAllAsync()
    {
        return await _context.SystemRoles
            .Where(x => _context.CurrentTenantId > 0 &&
                (x.TenantId == null || x.TenantId == _context.CurrentTenantId))
            .OrderBy(x => x.RoleName)
            .ToListAsync();
    }

    public async Task<SystemRole?>
        GetByIdAsync(
            long roleId)
    {
        return await _context.SystemRoles
            .FirstOrDefaultAsync(
                x => _context.CurrentTenantId > 0 && x.RoleId == roleId &&
                    (x.TenantId == null || x.TenantId == _context.CurrentTenantId));
    }
}