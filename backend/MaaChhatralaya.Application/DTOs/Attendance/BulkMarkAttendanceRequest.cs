using System.ComponentModel.DataAnnotations;

namespace MaaChhatralaya.Application.DTOs.Attendance;

/// <summary>Explicitly selected students of one branch, each with Present or Absent. Unselected students are never touched.</summary>
public sealed class BulkMarkAttendanceRequest
{
    public const int MaxEntries = 500;

    [Range(1, long.MaxValue)]
    public long BranchId { get; set; }

    [Required]
    [MinLength(1)]
    [MaxLength(MaxEntries)]
    public List<BulkMarkAttendanceEntry> Entries { get; set; } = [];
}

public sealed class BulkMarkAttendanceEntry
{
    [Range(1, long.MaxValue)]
    public long StudentId { get; set; }

    /// <summary>Required: a status is never assumed.</summary>
    [Required]
    public bool? IsPresent { get; set; }

    public string? Remarks { get; set; }
}

public sealed class BulkMarkAttendanceResultDto
{
    public long BranchId { get; set; }

    /// <summary>The hostel-local calendar date every record of the batch was marked for.</summary>
    public DateTime Date { get; set; }

    public int MarkedCount { get; set; }

    public int PresentCount { get; set; }

    public int AbsentCount { get; set; }

    public List<long> AttendanceIds { get; set; } = [];
}
