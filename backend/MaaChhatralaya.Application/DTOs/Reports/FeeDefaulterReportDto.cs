namespace MaaChhatralaya.Application.DTOs.Reports;

public sealed class FeeDefaulterReportDto
{
    public long StudentId { get; set; }

    public string StudentName { get; set; }
        = string.Empty;

    public decimal AssignedAmount { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal PendingAmount { get; set; }

    public decimal AllocatedAmount { get; set; }
    public decimal UnknownLegacyAmount { get; set; }
    public int UnknownAssignmentCount { get; set; }
    public decimal UnallocatedCredit { get; set; }
    public decimal LegacyPaymentAmount { get; set; }
}