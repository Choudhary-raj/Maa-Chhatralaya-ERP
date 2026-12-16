namespace MaaChhatralaya.Application.DTOs;

public class StudentLedgerDto
{
    public long StudentId { get; set; }

    public decimal TotalFee { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal PendingAmount { get; set; }

    public decimal AllocatedAmount { get; set; }
    public decimal UnknownLegacyAmount { get; set; }
    public int UnknownAssignmentCount { get; set; }
    public decimal UnallocatedCredit { get; set; }
    public decimal LegacyPaymentAmount { get; set; }
}