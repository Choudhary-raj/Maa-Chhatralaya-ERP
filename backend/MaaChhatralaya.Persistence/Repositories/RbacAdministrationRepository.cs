using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class RbacAdministrationRepository(HostelDbContext context) : IRbacAdministrationRepository
{
    public async Task LockCatalogAsync() =>
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended('rbac-catalog', {0L}));");

    public Task<User?> GetUserAsync(long tenantId, long userId) =>
        context.Users.AsNoTracking().Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.TenantId == tenantId && item.UserId == userId);

    public Task<SystemRole?> GetVisibleRoleAsync(long tenantId, long roleId) =>
        context.SystemRoles.SingleOrDefaultAsync(item => item.RoleId == roleId &&
            (item.TenantId == null || item.TenantId == tenantId));

    public Task<List<SystemRole>> GetVisibleRolesAsync(long tenantId) =>
        context.SystemRoles.AsNoTracking()
            .Where(item => item.TenantId == null || item.TenantId == tenantId)
            .OrderBy(item => item.RoleName).ThenBy(item => item.RoleId).ToListAsync();

    public Task<bool> TenantRoleCodeExistsAsync(long tenantId, string code) =>
        context.SystemRoles.AnyAsync(item => item.TenantId == tenantId && item.RoleCode == code);

    public Task<int> CountActiveAdminsAsync(long tenantId) =>
        context.Users.CountAsync(item => item.TenantId == tenantId && item.IsActive &&
            item.Role != null && item.Role.TenantId == null &&
            item.Role.IsSystemRole && item.Role.RoleCode == "ADMIN");

    public Task<int> CountActiveSuperAdminsAsync(long tenantId) =>
        context.Users.CountAsync(item => item.TenantId == tenantId && item.IsActive &&
            item.Role != null && item.Role.TenantId == null &&
            item.Role.IsSystemRole && item.Role.RoleCode == "SUPER_ADMIN");

    public Task<bool> IsPrimaryAdminAsync(long tenantId, long userId) =>
        context.Tenants.AnyAsync(item => item.TenantId == tenantId && item.PrimaryAdminUserId == userId);

    public Task<List<PermissionDefinition>> GetDefinitionsAsync() =>
        context.PermissionDefinitions.AsNoTracking().OrderBy(item => item.Code).ToListAsync();

    public Task<PermissionDefinition?> GetDefinitionAsync(string code) =>
        context.PermissionDefinitions.SingleOrDefaultAsync(item => item.Code == code);

    public Task<List<RolePermissionGrant>> GetEffectiveGrantsAsync(long tenantId, long roleId) =>
        (from grant in context.RolePermissionGrants.AsNoTracking()
         join role in context.SystemRoles.AsNoTracking() on grant.RoleId equals role.RoleId
         where role.RoleId == roleId && (role.TenantId == null || role.TenantId == tenantId) &&
             (grant.TenantId == tenantId || (grant.TenantId == null && role.TenantId == null))
         orderby grant.PermissionCode
         select grant).ToListAsync();

    public Task<RolePermissionGrant?> GetTenantGrantAsync(long tenantId, long roleId, string code) =>
        context.RolePermissionGrants.SingleOrDefaultAsync(item =>
            item.TenantId == tenantId && item.RoleId == roleId && item.PermissionCode == code);

    public async Task AddRoleAsync(SystemRole role) => await context.SystemRoles.AddAsync(role);
    public async Task AddDefinitionAsync(PermissionDefinition definition) => await context.PermissionDefinitions.AddAsync(definition);
    public async Task AddGrantAsync(RolePermissionGrant grant) => await context.RolePermissionGrants.AddAsync(grant);
    public void RemoveGrant(RolePermissionGrant grant) => context.RolePermissionGrants.Remove(grant);
    public async Task SaveChangesAsync() => await context.SaveChangesAsync();
}
