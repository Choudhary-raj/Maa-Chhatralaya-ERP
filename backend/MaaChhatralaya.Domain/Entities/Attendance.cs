namespace MaaChhatralaya.Domain.Entities;

public class Attendance
{
    public long AttendanceId { get; set; }

    public long TenantId { get; set; }

    public long StudentId { get; set; }

    /// <summary>The student's branch when the record was created. Null for records that predate it; never inferred or changed.</summary>
    public long? BranchId { get; set; }

    public DateTime AttendanceDate { get; set; }

    public bool IsPresent { get; set; }

    public string Remarks { get; set; }
        = string.Empty;

    public DateTime CreatedAt { get; set; }

    /// <summary>0 as marked; each correction adds 1.</summary>
    public int Version { get; set; }
}