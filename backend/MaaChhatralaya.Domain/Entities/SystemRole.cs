namespace MaaChhatralaya.Domain.Entities;

public class SystemRole
{
    public long RoleId { get; set; }

    public long? TenantId { get; set; }

    public string RoleCode { get; set; } = string.Empty;

    public string RoleName { get; set; } = string.Empty;

    public string Permissions { get; set; } = "{}";

    public bool IsSystemRole { get; set; }

    public DateTime CreatedAt { get; set; }
}