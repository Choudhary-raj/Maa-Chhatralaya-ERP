namespace MaaChhatralaya.Application.DTOs.Attendance;

public sealed class AttendanceDailyTrendDto
{
    public DateTime Date { get; set; }

    public decimal AttendancePercentage { get; set; }
}