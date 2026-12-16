namespace MaaChhatralaya.Domain.Entities;

public class Wing
{
    public long WingId { get; set; }

    public long TenantId { get; set; }

    public long BranchId { get; set; }

    public string WingName { get; set; } = string.Empty;

    public string? WingCode { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}
