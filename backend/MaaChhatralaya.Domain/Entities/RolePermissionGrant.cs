namespace MaaChhatralaya.Domain.Entities;

public sealed class RolePermissionGrant
{
    public long Id { get; set; }
    public long RoleId { get; set; }
    public long? TenantId { get; set; }
    public string PermissionCode { get; set; } = string.Empty;
}
