namespace MaaChhatralaya.Domain.Entities;

public sealed class PermissionDefinition
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public long? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
}
