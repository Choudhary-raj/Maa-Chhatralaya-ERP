namespace MaaChhatralaya.Application.DTOs.Reports;

public sealed class BranchOutstandingAmountDto
{
    public long BranchId { get; set; }
    public decimal OutstandingAmount { get; set; }
}

public sealed class BranchOutstandingReportDto
{
    public decimal TotalOutstandingAmount { get; set; }
    public decimal UnattributedOutstandingAmount { get; set; }
    public decimal UnknownLegacyAmount { get; set; }
    public int UnknownAssignmentCount { get; set; }
    public decimal LegacyPaymentAmount { get; set; }
    public decimal UnallocatedCredit { get; set; }
    public List<BranchOutstandingAmountDto> Branches { get; set; } = new();
}
