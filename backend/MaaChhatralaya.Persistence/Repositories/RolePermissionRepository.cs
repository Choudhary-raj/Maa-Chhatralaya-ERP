using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class RolePermissionRepository : IRolePermissionRepository
{
    private readonly HostelDbContext _context;

    public RolePermissionRepository(HostelDbContext context) => _context = context;

    public Task<bool> IsGrantedAsync(long userId, long tenantId, long roleId, string permission)
    {
        return _context.Users.AsNoTracking().AnyAsync(user =>
            user.UserId == userId &&
            user.TenantId == tenantId &&
            user.IsActive &&
            user.RoleId == roleId &&
            user.Role != null &&
            (user.Role.TenantId == null || user.Role.TenantId == tenantId) &&
            _context.RolePermissionGrants.Any(grant =>
                grant.RoleId == user.RoleId &&
                grant.PermissionCode == permission &&
                (grant.TenantId == tenantId ||
                    (grant.TenantId == null && user.Role.TenantId == null))));
    }
}
