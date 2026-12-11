namespace MaaChhatralaya.Application.DTOs.Reports;

public sealed class ComplaintSummaryReportDto
{
    public int TotalComplaints { get; set; }

    public int OpenComplaints { get; set; }

    public int ResolvedComplaints { get; set; }
}