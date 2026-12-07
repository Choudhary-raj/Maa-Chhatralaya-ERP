namespace MaaChhatralaya.Domain.Entities;

public class Attendance
{
    public long AttendanceId { get; set; }

    public long TenantId { get; set; }

    public long StudentId { get; set; }

    public DateTime AttendanceDate { get; set; }

    public bool IsPresent { get; set; }

    public string Remarks { get; set; }
        = string.Empty;

    public DateTime CreatedAt { get; set; }
}