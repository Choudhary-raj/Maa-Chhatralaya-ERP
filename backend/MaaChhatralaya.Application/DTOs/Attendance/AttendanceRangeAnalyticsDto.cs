namespace MaaChhatralaya.Application.DTOs.Attendance;

public sealed class AttendanceRangeAnalyticsDto
{
    public decimal AverageAttendancePercentage { get; set; }

    public decimal HighestAttendancePercentage { get; set; }

    public decimal LowestAttendancePercentage { get; set; }
}