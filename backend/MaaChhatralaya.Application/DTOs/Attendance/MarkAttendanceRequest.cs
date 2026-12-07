namespace MaaChhatralaya.Application.DTOs.Attendance;

public sealed class MarkAttendanceRequest
{
    public long StudentId { get; set; }

    public bool IsPresent { get; set; }

    public string Remarks { get; set; }
        = string.Empty;
}