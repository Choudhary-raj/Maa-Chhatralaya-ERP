using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace MaaChhatralaya.API.Authorization;

public sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;

public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly ICurrentUserService _currentUser;
    private readonly IRolePermissionRepository _permissions;

    public PermissionAuthorizationHandler(
        ICurrentUserService currentUser,
        IRolePermissionRepository permissions)
    {
        _currentUser = currentUser;
        _permissions = permissions;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated == true &&
            _currentUser.UserId > 0 && _currentUser.TenantId > 0 && _currentUser.RoleId > 0 &&
            await _permissions.IsGrantedAsync(
                _currentUser.UserId, _currentUser.TenantId, _currentUser.RoleId, requirement.Permission))
        {
            context.Succeed(requirement);
        }
    }
}
