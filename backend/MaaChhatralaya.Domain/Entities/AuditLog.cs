namespace MaaChhatralaya.Domain.Entities;

public class AuditLog
{
    public long AuditLogId { get; set; }

    public long TenantId { get; set; }

    public long UserId { get; set; }

    public string ModuleName { get; set; }
        = string.Empty;

    public string ActionName { get; set; }
        = string.Empty;

    public string EntityName { get; set; }
        = string.Empty;

    public long EntityId { get; set; }

    public string Description { get; set; }
        = string.Empty;

    public DateTime CreatedAt { get; set; }
}