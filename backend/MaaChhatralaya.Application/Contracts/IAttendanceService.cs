using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Attendance;
public interface IAttendanceService
{
    Task MarkAttendanceAsync(
        Attendance attendance);

    Task<List<Attendance>>
        GetByStudentIdAsync(
            long studentId);

    Task<List<Attendance>>
        GetByDateAsync(
            DateTime date);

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

}