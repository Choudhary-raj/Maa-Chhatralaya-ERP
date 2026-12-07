namespace MaaChhatralaya.Application.DTOs.Audit;

public sealed class AuditLogResponse
{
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