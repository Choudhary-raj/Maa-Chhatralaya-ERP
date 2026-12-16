namespace MaaChhatralaya.Domain.Entities;

public sealed class BalanceTransfer
{
    public long Id { get; set; }
    public long TenantId { get; set; }
    public long StudentId { get; set; }
    public long SourceBranchId { get; set; }
    public long DestinationBranchId { get; set; }
    public long ApprovedByUserId { get; set; }
    public DateTime ApprovedAt { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public string SnapshotToken { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
}
