namespace MaaChhatralaya.Application.DTOs.Reports;

public sealed class FeeCollectionReportDto
{
    public decimal TotalCollected { get; set; }

    public int TransactionCount { get; set; }

    public decimal AverageTransaction { get; set; }
}