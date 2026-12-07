namespace MaaChhatralaya.Application.DTOs.Dashboard;

public sealed class DashboardSummaryDto
{
    public int TotalStudents { get; set; }

    public int TotalBeds { get; set; }

    public int OccupiedBeds { get; set; }

    public int AvailableBeds { get; set; }

    public int OpenComplaints { get; set; }

    public int VisitorsInsideCampus { get; set; }

    public decimal TotalFeeCollection { get; set; }
}