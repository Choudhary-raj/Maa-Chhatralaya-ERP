namespace MaaChhatralaya.Application.DTOs.Reports;

public sealed class FeeDefaulterReportDto
{
    public long StudentId { get; set; }

    public string StudentName { get; set; }
        = string.Empty;

    public decimal AssignedAmount { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal PendingAmount { get; set; }
}