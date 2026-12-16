namespace MaaChhatralaya.Application.DTOs.BalanceTransfer;

public sealed class BalanceTransferItem
{
    public long AssignmentId { get; set; }
    public long? OwnerBranchId { get; set; }
    public decimal OutstandingAmount { get; set; }
}

public sealed class BalanceTransferPreview
{
    public long StudentId { get; set; }
    public long SourceBranchId { get; set; }
    public long DestinationBranchId { get; set; }
    public decimal OutstandingAmount { get; set; }
    public decimal UnattributedAmount { get; set; }
    public decimal UnknownLegacyAmount { get; set; }
    public int UnknownAssignmentCount { get; set; }
    public decimal LegacyPaymentAmount { get; set; }
    public decimal UnallocatedCredit { get; set; }
    public bool CanTransfer { get; set; }
    public string? BlockingReason { get; set; }
    public string SnapshotToken { get; set; } = string.Empty;
    public List<BalanceTransferItem> Assignments { get; set; } = new();
}

public sealed class BalanceTransferResponse
{
    public long TransferId { get; set; }
    public long StudentId { get; set; }
    public long SourceBranchId { get; set; }
    public long DestinationBranchId { get; set; }
    public decimal TotalAmount { get; set; }
    public long ApprovedByUserId { get; set; }
    public DateTime ApprovedAt { get; set; }
    public List<BalanceTransferItem> Assignments { get; set; } = new();
}
