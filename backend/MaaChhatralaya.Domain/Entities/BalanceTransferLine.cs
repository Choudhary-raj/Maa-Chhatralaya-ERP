namespace MaaChhatralaya.Domain.Entities;

public sealed class BalanceTransferLine
{
    public long Id { get; set; }
    public long TenantId { get; set; }
    public long BalanceTransferId { get; set; }
    public long StudentFeeAssignmentId { get; set; }
    public decimal Amount { get; set; }
}
