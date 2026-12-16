namespace MaaChhatralaya.Domain.Entities;

public class Branch
{
    public long BranchId { get; set; }

    public long TenantId { get; set; }

    public long? HostelId { get; set; }

    public bool IsMainBranch { get; set; }

    public string BranchCode { get; set; } = string.Empty;

    public string BranchName { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}