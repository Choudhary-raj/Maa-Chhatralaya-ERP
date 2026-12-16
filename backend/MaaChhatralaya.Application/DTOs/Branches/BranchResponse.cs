namespace MaaChhatralaya.Application.DTOs.Branches;

public sealed class BranchResponse
{
    public long BranchId { get; set; }

    public long TenantId { get; set; }

    public long? HostelId { get; set; }

    public string BranchCode { get; set; } = string.Empty;

    public string BranchName { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public bool IsMainBranch { get; set; }
}