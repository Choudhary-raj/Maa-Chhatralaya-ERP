using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IRbacAdministrationRepository
{
    Task LockCatalogAsync();
    Task<User?> GetUserAsync(long tenantId, long userId);
    Task<SystemRole?> GetVisibleRoleAsync(long tenantId, long roleId);
    Task<List<SystemRole>> GetVisibleRolesAsync(long tenantId);
    Task<bool> TenantRoleCodeExistsAsync(long tenantId, string code);
    Task<int> CountActiveAdminsAsync(long tenantId);
    Task<int> CountActiveSuperAdminsAsync(long tenantId);
    Task<List<PermissionDefinition>> GetDefinitionsAsync();
    Task<PermissionDefinition?> GetDefinitionAsync(string code);
    Task<List<RolePermissionGrant>> GetEffectiveGrantsAsync(long tenantId, long roleId);
    Task<bool> IsPrimaryAdminAsync(long tenantId, long userId);
    Task<RolePermissionGrant?> GetTenantGrantAsync(long tenantId, long roleId, string code);
    Task AddRoleAsync(SystemRole role);
    Task AddDefinitionAsync(PermissionDefinition definition);
    Task AddGrantAsync(RolePermissionGrant grant);
    void RemoveGrant(RolePermissionGrant grant);
    Task SaveChangesAsync();
}
