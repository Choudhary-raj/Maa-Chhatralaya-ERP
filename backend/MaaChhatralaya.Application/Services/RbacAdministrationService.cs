using System.Text.Json;
using System.Text.RegularExpressions;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Rbac;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class RbacAdministrationService(
    IRbacAdministrationRepository repository,
    IRolePermissionRepository permissions,
    ISubscriptionRepository subscriptions,
    IUserRepository users,
    ICurrentUserService currentUser,
    IAuditLogService audit,
    IUnitOfWork unitOfWork) : IRbacAdministrationService
{
    private static readonly HashSet<string> ReservedRoleCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "SUPER_ADMIN", "ADMIN", "WARDEN", "ACCOUNTANT", "STUDENT"
    };

    // Shared built-in customer roles a SUPER_ADMIN may assign without holding their customer-data permissions; SUPER_ADMIN itself is excluded.
    private static readonly HashSet<string> PlatformAssignableRoleCodes = new(StringComparer.Ordinal)
    {
        "ADMIN", "WARDEN", "ACCOUNTANT", "STUDENT"
    };

    public async Task<List<PermissionDefinition>> GetDefinitionsAsync()
    {
        await RequireManagerAsync();
        return await repository.GetDefinitionsAsync();
    }

    public async Task<PermissionDefinition> CreateDefinitionAsync(CreatePermissionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Code) || request.Code.Length > 100 ||
            !Regex.IsMatch(request.Code, "^[a-z][a-z0-9.-]*$") ||
            string.IsNullOrWhiteSpace(request.Description) || request.Description.Length > 500)
        {
            throw new BusinessRuleException("A valid permission code and description are required.");
        }

        PermissionDefinition? definition = null;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await LockTenantAsync();
            await repository.LockCatalogAsync();
            var actor = await RequireActorAsync();
            if (!IsSuperAdmin(actor))
            {
                throw new ForbiddenException("Only a system SUPER_ADMIN can create permission definitions.");
            }
            if (await repository.GetDefinitionAsync(request.Code) is not null)
            {
                throw new BusinessRuleException("Permission code already exists.");
            }

            definition = new PermissionDefinition
            {
                Code = request.Code,
                Description = request.Description.Trim(),
                CreatedByUserId = actor.UserId,
                CreatedAt = DateTime.UtcNow
            };
            await repository.AddDefinitionAsync(definition);
            await repository.SaveChangesAsync();
            if (request.BootstrapSuperAdmin)
            {
                if (await repository.GetTenantGrantAsync(actor.TenantId, actor.RoleId, request.Code) is null)
                {
                    await repository.AddGrantAsync(new RolePermissionGrant
                    {
                        RoleId = actor.RoleId, TenantId = actor.TenantId, PermissionCode = request.Code
                    });
                    await repository.SaveChangesAsync();
                }
            }
            await audit.LogAsync("RBAC", "CreatePermission", "PermissionDefinition", definition.Id,
                JsonSerializer.Serialize(new { definition.Code, request.BootstrapSuperAdmin, RoleId = actor.RoleId }));
        });
        return definition ?? throw new InvalidOperationException("Permission creation did not complete.");
    }

    public async Task<List<SystemRole>> GetRolesAsync()
    {
        await RequireManagerAsync();
        return await repository.GetVisibleRolesAsync(currentUser.TenantId);
    }

    public async Task<SystemRole> CreateRoleAsync(CreateRoleRequest request, long? cloneRoleId = null)
    {
        if (string.IsNullOrWhiteSpace(request.RoleCode) || request.RoleCode.Length > 50 ||
            !Regex.IsMatch(request.RoleCode, "^[A-Z][A-Z0-9_]*$") ||
            ReservedRoleCodes.Contains(request.RoleCode) ||
            string.IsNullOrWhiteSpace(request.RoleName) || request.RoleName.Length > 100)
        {
            throw new BusinessRuleException("A valid non-reserved role code and name are required.");
        }

        SystemRole? role = null;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await LockTenantAsync();
            var actor = await RequireManagerAsync();
            if (await repository.TenantRoleCodeExistsAsync(actor.TenantId, request.RoleCode))
            {
                throw new BusinessRuleException("Role code already exists in this tenant.");
            }
            var codes = new List<string>();
            if (cloneRoleId.HasValue)
            {
                var source = await GetRoleAsync(cloneRoleId.Value);
                codes = (await repository.GetEffectiveGrantsAsync(actor.TenantId, source.RoleId))
                    .Select(item => item.PermissionCode).Distinct(StringComparer.Ordinal)
                    // A clone is a new role, so it never inherits an owner-only permission.
                    .Where(code => !PermissionCodes.OwnerOnlyPermissions.Contains(code) &&
                        !PermissionCodes.IsBuiltInRoleOnly(code)).ToList();
                await RequireAuthorityAsync(actor, codes);
                var definitions = await repository.GetDefinitionsAsync();
                if (codes.Except(definitions.Select(item => item.Code), StringComparer.Ordinal).Any())
                {
                    throw new BusinessRuleException("The source role contains an undefined permission.");
                }
            }
            role = new SystemRole
            {
                TenantId = actor.TenantId, RoleCode = request.RoleCode,
                RoleName = request.RoleName.Trim(), IsSystemRole = false, CreatedAt = DateTime.UtcNow
            };
            await repository.AddRoleAsync(role);
            await repository.SaveChangesAsync();
            foreach (var code in codes)
            {
                await repository.AddGrantAsync(new RolePermissionGrant
                {
                    TenantId = actor.TenantId, RoleId = role.RoleId, PermissionCode = code
                });
            }
            await repository.SaveChangesAsync();
            await audit.LogAsync("RBAC", cloneRoleId.HasValue ? "CloneRole" : "CreateRole", "SystemRole", role.RoleId,
                JsonSerializer.Serialize(new { role.RoleCode, role.RoleName, SourceRoleId = cloneRoleId, Permissions = codes }));
        });
        return role ?? throw new InvalidOperationException("Role creation did not complete.");
    }

    public async Task RenameRoleAsync(long roleId, string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
        {
            throw new BusinessRuleException("A valid role name is required.");
        }
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await LockTenantAsync();
            await RequireManagerAsync();
            var role = await GetEditableRoleAsync(roleId);
            var previous = role.RoleName;
            role.RoleName = name.Trim();
            if (previous == role.RoleName)
            {
                return;
            }
            await repository.SaveChangesAsync();
            await audit.LogAsync("RBAC", "RenameRole", "SystemRole", role.RoleId,
                JsonSerializer.Serialize(new { Before = previous, After = role.RoleName }));
        });
    }

    public async Task<List<EffectivePermissionDto>> GetRolePermissionsAsync(long roleId)
    {
        await RequireManagerAsync();
        var role = await GetRoleAsync(roleId);
        var grants = await repository.GetEffectiveGrantsAsync(currentUser.TenantId, roleId);
        // Stored grants stay listed for other roles so that they can still be seen and revoked.
        return ToPermissions(IsBuiltInOwner(role) ? grants.Concat(BuiltInGrants(role)) : grants);
    }

    public async Task SetRolePermissionAsync(long roleId, string code, bool grant)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await LockTenantAsync();
            var actor = await RequireManagerAsync();
            var role = await GetEditableRoleAsync(roleId);
            // Revoking stays possible so a stray row can be cleaned up; only granting is refused.
            if (grant && PermissionCodes.OwnerOnlyPermissions.Contains(code))
            {
                throw new BusinessRuleException(
                    "This permission is reserved for the built-in ADMIN and SUPER_ADMIN roles until " +
                    "Hostel/Branch scope is enforced, so it cannot be granted to another role.");
            }
            if (await repository.GetDefinitionAsync(code) is null)
            {
                throw new NotFoundException("Permission definition not found.");
            }
            // Editable roles are never shared built-in roles, so a built-in-role-only permission cannot be granted.
            if (grant && PermissionCodes.IsBuiltInRoleOnly(code))
            {
                throw new BusinessRuleException(
                    code == PermissionCodes.ViewStudents
                        ? "This permission is reserved for the built-in ADMIN, WARDEN and ACCOUNTANT roles until " +
                          "Hostel/Branch scope is enforced, so it cannot be granted to a custom role."
                        : "This permission is reserved for the built-in ADMIN, SUPER_ADMIN and WARDEN roles until " +
                          "Hostel/Branch scope is enforced, so it cannot be granted to a custom role.");
            }
            await RequireAuthorityAsync(actor, new[] { code });
            var existing = await repository.GetTenantGrantAsync(actor.TenantId, role.RoleId, code);
            if (grant == (existing is not null))
            {
                return;
            }
            if (grant)
            {
                await repository.AddGrantAsync(new RolePermissionGrant
                {
                    TenantId = actor.TenantId, RoleId = role.RoleId, PermissionCode = code
                });
            }
            else
            {
                repository.RemoveGrant(existing!);
            }
            await repository.SaveChangesAsync();
            await audit.LogAsync("RBAC", grant ? "GrantPermission" : "RevokePermission", "SystemRole", role.RoleId,
                JsonSerializer.Serialize(new { Permission = code, Before = !grant, After = grant }));
        });
    }

    public async Task<List<EffectivePermissionDto>> GetEffectivePermissionsAsync(long userId)
    {
        var actor = await RequireActorAsync();
        if (userId != actor.UserId)
        {
            await RequireManagerAsync();
        }
        var user = await repository.GetUserAsync(actor.TenantId, userId)
            ?? throw new NotFoundException("User not found.");
        if (user.Role is null || (user.Role.TenantId is not null && user.Role.TenantId != actor.TenantId))
        {
            throw new BusinessRuleException("User role is not valid for this tenant.");
        }
        // What the user can actually use: the correction permissions follow the built-in role,
        // never a grant row, while delegation is disabled.
        var sharedRole = user.Role is { TenantId: null, IsSystemRole: true };
        var grants = (await repository.GetEffectiveGrantsAsync(actor.TenantId, user.RoleId))
            .Where(item => !PermissionCodes.BuiltInOwnerPermissions.Contains(item.PermissionCode))
            // A stray stored grant of a built-in-role-only permission on a custom role is not usable, so not listed.
            .Where(item => !PermissionCodes.IsBuiltInRoleOnly(item.PermissionCode) ||
                (sharedRole && PermissionCodes.BuiltInRoleCodesFor(item.PermissionCode).Contains(user.Role!.RoleCode)));
        return ToPermissions(user.IsActive && IsBuiltInOwner(user.Role)
            ? grants.Concat(BuiltInGrants(user.Role))
            : grants);
    }

    public async Task AssignRoleAsync(long userId, long roleId)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await LockTenantAsync();
            var actor = await RequireManagerAsync();
            var target = await repository.GetUserAsync(actor.TenantId, userId)
                ?? throw new NotFoundException("User not found.");
            EnsureCanManageTarget(actor, target);
            var role = await GetRoleAsync(roleId);
            await ValidateAssignableRoleAsync(actor, role);
            if (target.RoleId == roleId)
            {
                return;
            }
            if (role is not { TenantId: null, IsSystemRole: true, RoleCode: "ADMIN" })
            {
                await EnsureNotPrimaryAdminAsync(target);
                await EnsureAdminRemainsAsync(target);
            }
            if (role is not { TenantId: null, IsSystemRole: true, RoleCode: "SUPER_ADMIN" })
            {
                await EnsureSuperAdminRemainsAsync(target);
            }
            await users.AssignRoleInTransactionAsync(target.UserId, actor.TenantId, roleId);
            await audit.LogAsync("RBAC", "AssignRole", "User", target.UserId,
                JsonSerializer.Serialize(new { BeforeRoleId = target.RoleId, AfterRoleId = roleId }));
        });
    }

    public async Task DeactivateUserAsync(long userId)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await LockTenantAsync();
            var actor = await RequireActorAsync();
            var target = await repository.GetUserAsync(actor.TenantId, userId)
                ?? throw new NotFoundException("User not found.");
            EnsureCanManageTarget(actor, target);
            if (!target.IsActive)
            {
                return;
            }
            await EnsureNotPrimaryAdminAsync(target);
            await EnsureAdminRemainsAsync(target);
            await EnsureSuperAdminRemainsAsync(target);
            await users.DeactivateAsync(target);
            await audit.LogAsync("RBAC", "DeactivateUser", "User", target.UserId,
                JsonSerializer.Serialize(new { Before = true, After = false }));
        });
    }

    public async Task UpdateUserProfileAsync(long userId, string fullName, string? email, string? phone)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await LockTenantAsync();
            var actor = await RequireActorAsync();
            var target = await repository.GetUserAsync(actor.TenantId, userId)
                ?? throw new NotFoundException("User not found.");
            EnsureCanManageTarget(actor, target);
            target.FullName = fullName;
            target.Email = email;
            target.Phone = phone;
            await users.UpdateAsync(target);
        });
    }

    public async Task ValidateUserCreationAsync(User user)
    {
        await LockTenantAsync();
        var actor = await RequireManagerAsync();
        var role = await repository.GetVisibleRoleAsync(user.TenantId, user.RoleId)
            ?? throw new NotFoundException("Role not found.");
        if (user.TenantId != actor.TenantId)
        {
            if (!IsSuperAdmin(actor))
            {
                throw new ForbiddenException("Only SUPER_ADMIN can bootstrap a tenant administrator.");
            }
            if (role is not { TenantId: null, IsSystemRole: true, RoleCode: "ADMIN" } ||
                await repository.CountActiveAdminsAsync(user.TenantId) != 0)
            {
                throw new BusinessRuleException("Cross-tenant creation is limited to the first active ADMIN.");
            }
        }
        await ValidateAssignableRoleAsync(actor, role, user.TenantId);
    }

    private async Task ValidateAssignableRoleAsync(User actor, SystemRole role, long? targetTenantId = null)
    {
        if (role.TenantId is null && !IsSuperAdmin(actor))
        {
            throw new ForbiddenException("Only SUPER_ADMIN can assign a shared system role.");
        }
        if (role.TenantId is null && (!role.IsSystemRole || !ReservedRoleCodes.Contains(role.RoleCode)))
        {
            throw new BusinessRuleException("The shared role is not a supported system role.");
        }
        if (role.TenantId is not null && (role.IsSystemRole || ReservedRoleCodes.Contains(role.RoleCode)))
        {
            throw new BusinessRuleException("The tenant role has an invalid reserved code.");
        }
        var grants = await repository.GetEffectiveGrantsAsync(targetTenantId ?? actor.TenantId, role.RoleId);
        var requested = grants.Select(item => item.PermissionCode);
        // Platform exception (Raj, 2026-12-19): only for the platform-only SUPER_ADMIN assigning a shared built-in customer
        // role (incl. the first-ADMIN bootstrap), and only for the customer-data read permissions it must never hold.
        // Every other permission of the role is still checked, so this is no general bypass; custom roles and ordinary
        // delegation use the full check. Role-administration permission, tenant checks, primary-ADMIN protection and
        // audit run in the callers and are unchanged.
        if (role is { TenantId: null, IsSystemRole: true } && IsSuperAdmin(actor) &&
            PlatformAssignableRoleCodes.Contains(role.RoleCode))
        {
            requested = requested.Where(code => !PermissionCodes.PlatformExcludedCustomerDataPermissions.Contains(code));
        }
        await RequireAuthorityAsync(actor, requested);
    }

    // Runs under the tenant lock that designation also takes, so neither can slip past the other.
    private async Task EnsureNotPrimaryAdminAsync(User target)
    {
        if (await repository.IsPrimaryAdminAsync(target.TenantId, target.UserId))
        {
            throw new BusinessRuleException(
                "The designated Primary ADMIN must be replaced before this change.");
        }
    }

    private async Task EnsureAdminRemainsAsync(User target)
    {
        if (target.IsActive && target.Role is { TenantId: null, IsSystemRole: true, RoleCode: "ADMIN" } &&
            await repository.CountActiveAdminsAsync(target.TenantId) <= 1)
        {
            throw new BusinessRuleException("The last active tenant ADMIN cannot be removed.");
        }
    }

    // Only a system SUPER_ADMIN may reassign, deactivate or modify a SUPER_ADMIN user.
    private static void EnsureCanManageTarget(User actor, User target)
    {
        if (IsSuperAdmin(target) && !IsSuperAdmin(actor))
        {
            throw new ForbiddenException("Only a system SUPER_ADMIN can change a SUPER_ADMIN user.");
        }
    }

    private async Task EnsureSuperAdminRemainsAsync(User target)
    {
        if (target.IsActive && IsSuperAdmin(target) &&
            await repository.CountActiveSuperAdminsAsync(target.TenantId) <= 1)
        {
            throw new BusinessRuleException("The last active tenant SUPER_ADMIN cannot be removed.");
        }
    }

    private async Task LockTenantAsync()
    {
        if (currentUser.TenantId <= 0 || !await subscriptions.LockTenantAsync(currentUser.TenantId))
        {
            throw new ForbiddenException("A valid tenant is required.");
        }
    }

    private async Task<User> RequireActorAsync()
    {
        var actor = await repository.GetUserAsync(currentUser.TenantId, currentUser.UserId);
        if (actor is null || !actor.IsActive || actor.RoleId != currentUser.RoleId ||
            actor.Role is null || (actor.Role.TenantId is not null && actor.Role.TenantId != actor.TenantId))
        {
            throw new ForbiddenException("The current user or role is no longer valid.");
        }
        return actor;
    }

    private async Task<User> RequireManagerAsync()
    {
        var actor = await RequireActorAsync();
        if (!await permissions.IsGrantedAsync(actor.UserId, actor.TenantId, actor.RoleId, PermissionCodes.ManageRoles))
        {
            throw new ForbiddenException("The role-administration permission is required.");
        }
        return actor;
    }

    private async Task RequireAuthorityAsync(User actor, IEnumerable<string> requested)
    {
        var own = (await repository.GetEffectiveGrantsAsync(actor.TenantId, actor.RoleId))
            .Select(item => item.PermissionCode).ToHashSet(StringComparer.Ordinal);
        if (requested.Any(code => !own.Contains(code)))
        {
            throw new ForbiddenException("Cannot delegate permissions beyond your own authority.");
        }
    }

    private async Task<SystemRole> GetRoleAsync(long roleId) =>
        await repository.GetVisibleRoleAsync(currentUser.TenantId, roleId)
        ?? throw new NotFoundException("Role not found.");

    private async Task<SystemRole> GetEditableRoleAsync(long roleId)
    {
        var role = await GetRoleAsync(roleId);
        if (role.TenantId != currentUser.TenantId || role.IsSystemRole)
        {
            throw new BusinessRuleException("Shared system roles cannot be changed; clone the role instead.");
        }
        return role;
    }

    private static bool IsSuperAdmin(User user) =>
        user.Role is { TenantId: null, IsSystemRole: true, RoleCode: "SUPER_ADMIN" };

    private static bool IsBuiltInOwner(SystemRole role) =>
        role is { TenantId: null, IsSystemRole: true, RoleCode: "ADMIN" or "SUPER_ADMIN" };

    private static IEnumerable<RolePermissionGrant> BuiltInGrants(SystemRole role) =>
        PermissionCodes.BuiltInOwnerPermissions.Select(code =>
            new RolePermissionGrant { RoleId = role.RoleId, PermissionCode = code });

    private static List<EffectivePermissionDto> ToPermissions(IEnumerable<RolePermissionGrant> grants) =>
        grants.GroupBy(item => item.PermissionCode, StringComparer.Ordinal)
            .OrderBy(item => item.Key, StringComparer.Ordinal)
            .Select(item => new EffectivePermissionDto
            {
                Code = item.Key, GlobalGrant = item.Any(grant => grant.TenantId is null),
                TenantGrant = item.Any(grant => grant.TenantId is not null)
            }).ToList();
}
