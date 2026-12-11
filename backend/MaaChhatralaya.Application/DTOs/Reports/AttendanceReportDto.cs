namespace MaaChhatralaya.Application.DTOs.Reports;

public sealed class AttendanceReportDto
{
    public int TotalStudents { get; set; }

    public int PresentToday { get; set; }

    public int AbsentToday { get; set; }

    public decimal AttendancePercentage { get; set; }
}