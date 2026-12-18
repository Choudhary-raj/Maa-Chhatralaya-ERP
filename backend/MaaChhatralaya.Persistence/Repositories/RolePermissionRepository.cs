using MaaChhatralaya.Application.Common;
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
        var builtInForOwners = PermissionCodes.BuiltInOwnerPermissions.Contains(permission);
        // Owner-only permissions are never conferred by a stored grant row, whichever role holds it.
        var storedGrantsApply = !PermissionCodes.OwnerOnlyPermissions.Contains(permission);
        // Built-in-role-only permissions: a stored grant counts only on a shared built-in role; a stray row on
        // a custom role (or a tenant copy of a built-in role name) is ignored.
        var builtInRolesOnly = PermissionCodes.IsBuiltInRoleOnly(permission);
        var builtInRoleCodes = PermissionCodes.BuiltInRoleCodesFor(permission);

        return _context.Users.AsNoTracking().AnyAsync(user =>
            user.UserId == userId &&
            user.TenantId == tenantId &&
            user.IsActive &&
            user.RoleId == roleId &&
            user.Role != null &&
            (user.Role.TenantId == null || user.Role.TenantId == tenantId) &&
            ((builtInForOwners &&
                user.Role.TenantId == null &&
                user.Role.IsSystemRole &&
                (user.Role.RoleCode == "ADMIN" || user.Role.RoleCode == "SUPER_ADMIN")) ||
            (storedGrantsApply &&
                (!builtInRolesOnly ||
                    (user.Role.TenantId == null && user.Role.IsSystemRole &&
                        builtInRoleCodes.Contains(user.Role.RoleCode))) &&
                _context.RolePermissionGrants.Any(grant =>
                    grant.RoleId == user.RoleId &&
                    grant.PermissionCode == permission &&
                    (grant.TenantId == tenantId ||
                        (grant.TenantId == null && user.Role.TenantId == null))))));
    }
}
