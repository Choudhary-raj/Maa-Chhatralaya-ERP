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
            .OrderBy(x => x.RoleName)
            .ToListAsync();
    }

    public async Task<SystemRole?>
        GetByIdAsync(
            long roleId)
    {
        return await _context.SystemRoles
            .FirstOrDefaultAsync(
                x => x.RoleId == roleId);
    }
}