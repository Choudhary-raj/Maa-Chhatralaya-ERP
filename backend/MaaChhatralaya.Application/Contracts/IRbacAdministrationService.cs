using MaaChhatralaya.Application.DTOs.Rbac;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IRbacAdministrationService
{
    Task<List<PermissionDefinition>> GetDefinitionsAsync();
    Task<PermissionDefinition> CreateDefinitionAsync(CreatePermissionRequest request);
    Task<List<SystemRole>> GetRolesAsync();
    Task<SystemRole> CreateRoleAsync(CreateRoleRequest request, long? cloneRoleId = null);
    Task RenameRoleAsync(long roleId, string name);
    Task<List<EffectivePermissionDto>> GetRolePermissionsAsync(long roleId);
    Task SetRolePermissionAsync(long roleId, string code, bool grant);
    Task<List<EffectivePermissionDto>> GetEffectivePermissionsAsync(long userId);
    Task AssignRoleAsync(long userId, long roleId);
    Task DeactivateUserAsync(long userId);
    Task UpdateUserProfileAsync(long userId, string fullName, string? email, string? phone);
    Task ValidateUserCreationAsync(User user);
}
