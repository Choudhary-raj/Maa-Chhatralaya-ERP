namespace MaaChhatralaya.Domain.Entities;

public class PaymentAllocation
{
    public long Id { get; set; }

    public long TenantId { get; set; }

    public long FeeTransactionId { get; set; }

    public long StudentFeeAssignmentId { get; set; }

    public decimal AllocatedAmount { get; set; }

    public DateTime CreatedAt { get; set; }
}
