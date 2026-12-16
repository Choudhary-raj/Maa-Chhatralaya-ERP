namespace MaaChhatralaya.Application.DTOs.Reports;

public sealed class FeeCollectionReportDto
{
    public decimal TotalCollected { get; set; }

    public int TransactionCount { get; set; }

    public decimal AverageTransaction { get; set; }
    public decimal LegacyPaymentAmount { get; set; }
    public decimal UnallocatedCredit { get; set; }
    public decimal UnknownLegacyAmount { get; set; }
    public int UnknownAssignmentCount { get; set; }
}