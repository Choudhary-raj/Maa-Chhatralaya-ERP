namespace MaaChhatralaya.Application.DTOs.Dashboard;

public sealed class DashboardSummaryDto
{
    public int TotalStudents { get; set; }

    public int TotalBeds { get; set; }

    public int OccupiedBeds { get; set; }

    public int VacantBeds { get; set; }

    public decimal OccupancyPercentage { get; set; }

    public decimal TotalCollection { get; set; }
    public decimal LegacyPaymentAmount { get; set; }
    public decimal UnallocatedCredit { get; set; }
    public decimal UnknownLegacyAmount { get; set; }
    public int UnknownAssignmentCount { get; set; }

    public int TransactionCount { get; set; }

    public int TotalComplaints { get; set; }

    public int OpenComplaints { get; set; }

    public int VisitorsInsideCampus { get; set; }

    public int PresentToday { get; set; }

    public int AbsentToday { get; set; }

    public decimal AttendancePercentage { get; set; }
}