using System.ComponentModel.DataAnnotations;

namespace MaaChhatralaya.Application.DTOs.Rbac;

public sealed class CreatePermissionRequest
{
    [Required, StringLength(100), RegularExpression("^[a-z][a-z0-9.-]*$")]
    public string Code { get; set; } = string.Empty;
    [Required, StringLength(500)]
    public string Description { get; set; } = string.Empty;
    public bool BootstrapSuperAdmin { get; set; }
}

public sealed class CreateRoleRequest
{
    [Required, StringLength(50), RegularExpression("^[A-Z][A-Z0-9_]*$")]
    public string RoleCode { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string RoleName { get; set; } = string.Empty;
}

public sealed class RenameRoleRequest
{
    [Required, StringLength(100)]
    public string RoleName { get; set; } = string.Empty;
}

public sealed class EffectivePermissionDto
{
    public string Code { get; set; } = string.Empty;
    public bool GlobalGrant { get; set; }
    public bool TenantGrant { get; set; }
}
