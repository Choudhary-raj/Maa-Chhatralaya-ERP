namespace MaaChhatralaya.Application.DTOs.Attendance;

/// <summary>
/// Branch-wise attendance figures. They count only the records marked for the branch (stored
/// <c>Attendance.BranchId</c>); legacy records without a branch and students who were never marked are
/// not part of them. The percentage is present divided by total marked, and is null when nothing was marked.
/// </summary>
public class BranchAttendanceFiguresDto
{
    public const string PercentageName = "Marked Attendance Percentage";

    public long BranchId { get; set; }

    public int PresentCount { get; set; }

    public int AbsentCount { get; set; }

    public int TotalMarked { get; set; }

    public decimal? MarkedAttendancePercentage { get; set; }

    public string MarkedAttendancePercentageLabel => PercentageName;
}

/// <summary>Today's figures for a branch, using the local date of the branch's linked hostel.</summary>
public sealed class BranchAttendanceSummaryDto : BranchAttendanceFiguresDto
{
    public DateTime Date { get; set; }
}

public sealed class BranchAttendanceRangeDto : BranchAttendanceFiguresDto
{
    public DateTime FromDate { get; set; }

    public DateTime ToDate { get; set; }
}

/// <summary>One day with at least one marked record. Days with no marked record are not listed.</summary>
public sealed class BranchAttendanceDailyDto : BranchAttendanceFiguresDto
{
    public DateTime Date { get; set; }
}

/// <summary>One branch of a hostel in the breakdown. Inactive branches are included (history stays readable).</summary>
public sealed class HostelBranchAttendanceDto : BranchAttendanceFiguresDto
{
    public string BranchName { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}

/// <summary>Combined figures of all the branches listed (present, absent, total marked, percentage).</summary>
public sealed class HostelAttendanceCombinedDto
{
    public int PresentCount { get; set; }

    public int AbsentCount { get; set; }

    public int TotalMarked { get; set; }

    public decimal? MarkedAttendancePercentage { get; set; }

    public string MarkedAttendancePercentageLabel => BranchAttendanceFiguresDto.PercentageName;
}

/// <summary>
/// Marked attendance of every branch of one hostel for a period. Only records stored with a branch are
/// counted, so legacy records without one belong to no branch and are not part of any figure.
/// </summary>
public sealed class HostelAttendanceBreakdownDto
{
    public long HostelId { get; set; }

    public string TimeZone { get; set; } = string.Empty;

    public DateTime FromDate { get; set; }

    public DateTime ToDate { get; set; }

    public List<HostelBranchAttendanceDto> Branches { get; set; } = [];

    public HostelAttendanceCombinedDto Combined { get; set; } = new();
}

/// <summary>An active student of the branch with no attendance record for the date (neither present nor absent).</summary>
public sealed class PendingAttendanceStudentDto
{
    public long StudentId { get; set; }

    public string StudentCode { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public long RoomId { get; set; }

    public long BedId { get; set; }
}

/// <summary>
/// Students currently assigned to a branch whose attendance is not marked for the branch's hostel-local date.
/// Pending is not Absent: absence is only ever a marked record.
/// </summary>
public sealed class PendingAttendanceDto
{
    public long BranchId { get; set; }

    public DateTime Date { get; set; }

    public string TimeZone { get; set; } = string.Empty;

    public int EligibleStudents { get; set; }

    public int MarkedCount { get; set; }

    public int PendingCount { get; set; }

    public List<PendingAttendanceStudentDto> Students { get; set; } = [];
}
