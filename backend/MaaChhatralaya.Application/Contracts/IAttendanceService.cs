using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Attendance;
public interface IAttendanceService
{
    Task MarkAttendanceAsync(
        Attendance attendance);

    Task<List<Attendance>>
        GetByStudentIdAsync(
            long studentId,
            long? branchId = null);

    Task<List<Attendance>>
        GetByDateAsync(
            DateTime date,
            long? branchId = null);

    Task<AttendanceRangeAnalyticsDto>
        GetRangeAnalyticsAsync(
            DateTime fromDate,
            DateTime toDate);

    Task<AttendanceAnalyticsDto>
    GetAnalyticsSummaryAsync();

Task<List<AttendanceDailyTrendDto>>
    GetMonthlyTrendAsync(
        int? month,
        int? year);

    /// <summary>Branch-wise figures from marked records with the stored branch only.</summary>
    Task<BranchAttendanceSummaryDto> GetBranchSummaryAsync(long branchId);

    Task<BranchAttendanceRangeDto> GetBranchRangeAsync(
        long branchId,
        DateTime fromDate,
        DateTime toDate);

    /// <summary>
    /// Per-branch marked figures of one hostel. Without dates, the period is today in the hostel's own time zone.
    /// </summary>
    /// <summary>
    /// Active students currently in the branch with no record for today in its hostel's time zone.
    /// Needs an active branch linked to an active hostel, like marking does.
    /// </summary>
    Task<PendingAttendanceDto> GetPendingAsync(long branchId);

    /// <summary>Marks the selected students of one branch in one atomic batch, for the hostel-local date.</summary>
    Task<BulkMarkAttendanceResultDto> MarkBulkAsync(BulkMarkAttendanceRequest request);

    Task<HostelAttendanceBreakdownDto> GetHostelBreakdownAsync(
        long hostelId,
        DateTime? fromDate,
        DateTime? toDate);

    Task<List<BranchAttendanceDailyDto>> GetBranchMonthlyAsync(
        long branchId,
        int? month,
        int? year);

}