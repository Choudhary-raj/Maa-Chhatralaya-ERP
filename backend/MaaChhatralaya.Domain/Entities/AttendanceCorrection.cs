namespace MaaChhatralaya.Domain.Entities;

/// <summary>One change to an attendance record. Rows are only ever added.</summary>
public class AttendanceCorrection
{
    public const int MaxReasonLength = 500;

    public long AttendanceCorrectionId { get; set; }

    public long TenantId { get; set; }

    public long AttendanceId { get; set; }

    /// <summary>The attendance version that this correction produced.</summary>
    public int Version { get; set; }

    public bool OldIsPresent { get; set; }

    public bool NewIsPresent { get; set; }

    public string OldRemarks { get; set; } = string.Empty;

    public string NewRemarks { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public long CorrectedByUserId { get; set; }

    public DateTime CorrectedAtUtc { get; set; }

    // The student's hostel when the correction was made. The attendance record does not store
    // the hostel it was marked under, so these must not be read as the original hostel.
    public long? HostelIdAtCorrection { get; set; }

    public string? TimeZoneAtCorrection { get; set; }
}
