namespace MaaChhatralaya.Domain.Entities;

public class Tenant
{
    public long TenantId { get; set; }

    /// <summary>The business's designated ADMIN. A label only: it grants no permission.</summary>
    public long? PrimaryAdminUserId { get; set; }

    public string TenantCode { get; set; } = string.Empty;

    public string OrganizationName { get; set; } = string.Empty;

    public string BusinessMode { get; set; } = string.Empty;

    public bool FlatModeEnabled { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
