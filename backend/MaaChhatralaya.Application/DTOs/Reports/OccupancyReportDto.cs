namespace MaaChhatralaya.Application.DTOs.Reports;

public sealed class OccupancyReportDto
{
    public int TotalBeds { get; set; }

    public int OccupiedBeds { get; set; }

    public int VacantBeds { get; set; }

    public decimal OccupancyPercentage { get; set; }
}