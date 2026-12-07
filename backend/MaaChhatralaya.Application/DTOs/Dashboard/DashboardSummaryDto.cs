namespace MaaChhatralaya.Application.DTOs.Dashboard;

public class DashboardSummaryDto
{
    public int TotalStudents { get; set; }

    public int OccupiedBeds { get; set; }

    public int VacantBeds { get; set; }

    public decimal TotalCollection { get; set; }
}