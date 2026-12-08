namespace MaaChhatralaya.Application.DTOs.Attendance;

public sealed class AttendanceAnalyticsDto
{
    public int TotalStudents { get; set; }

    public int PresentToday { get; set; }

    public int AbsentToday { get; set; }

    public decimal AttendancePercentage { get; set; }
}