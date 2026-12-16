using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Rbac;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/rbac")]
[Authorize]
public sealed class RbacAdministrationController(
    IRbacAdministrationService service,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("permissions")]
    [Authorize(Policy = PermissionCodes.ManageRoles)]
    public async Task<IActionResult> GetPermissions() => Ok(await service.GetDefinitionsAsync());

    [HttpPost("permissions")]
    [Authorize(Roles = "SUPER_ADMIN")]
    public async Task<IActionResult> CreatePermission(CreatePermissionRequest request) =>
        Ok(await service.CreateDefinitionAsync(request));

    [HttpGet("roles")]
    [Authorize(Policy = PermissionCodes.ManageRoles)]
    public async Task<IActionResult> GetRoles() => Ok(await service.GetRolesAsync());

    [HttpPost("roles")]
    [Authorize(Policy = PermissionCodes.ManageRoles)]
    public async Task<IActionResult> CreateRole(CreateRoleRequest request) => Ok(await service.CreateRoleAsync(request));

    [HttpPost("roles/{roleId:long}/clone")]
    [Authorize(Policy = PermissionCodes.ManageRoles)]
    public async Task<IActionResult> CloneRole(long roleId, CreateRoleRequest request) =>
        Ok(await service.CreateRoleAsync(request, roleId));

    [HttpPut("roles/{roleId:long}")]
    [Authorize(Policy = PermissionCodes.ManageRoles)]
    public async Task<IActionResult> RenameRole(long roleId, RenameRoleRequest request)
    {
        await service.RenameRoleAsync(roleId, request.RoleName);
        return NoContent();
    }

    [HttpGet("roles/{roleId:long}/permissions")]
    [Authorize(Policy = PermissionCodes.ManageRoles)]
    public async Task<IActionResult> GetRolePermissions(long roleId) =>
        Ok(await service.GetRolePermissionsAsync(roleId));

    [HttpPut("roles/{roleId:long}/permissions/{code}")]
    [Authorize(Policy = PermissionCodes.ManageRoles)]
    public async Task<IActionResult> Grant(long roleId, string code)
    {
        await service.SetRolePermissionAsync(roleId, code, true);
        return NoContent();
    }

    [HttpDelete("roles/{roleId:long}/permissions/{code}")]
    [Authorize(Policy = PermissionCodes.ManageRoles)]
    public async Task<IActionResult> Revoke(long roleId, string code)
    {
        await service.SetRolePermissionAsync(roleId, code, false);
        return NoContent();
    }

    [HttpGet("me/permissions")]
    public async Task<IActionResult> GetMyPermissions() =>
        Ok(await service.GetEffectivePermissionsAsync(currentUser.UserId));

    [HttpGet("users/{userId:long}/permissions")]
    [Authorize(Policy = PermissionCodes.ManageRoles)]
    public async Task<IActionResult> GetUserPermissions(long userId) =>
        Ok(await service.GetEffectivePermissionsAsync(userId));
}
