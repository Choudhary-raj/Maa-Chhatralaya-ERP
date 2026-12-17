using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public sealed record PresentAttendance(DateTime AttendanceDate, long? HostelId);

public interface IAttendanceRepository
{
    Task AddAsync(
        Attendance attendance);

    Task<List<Attendance>>
        GetByStudentIdAsync(
            long studentId,
            long tenantId);

    Task<List<Attendance>>
        GetByDateAsync(
            DateTime date,
            long tenantId);

    Task SaveChangesAsync();

    Task<int> GetTotalStudentsAsync(
    long tenantId);

/// <summary>Present records in the date range, with the hostel of the student's current branch.</summary>
Task<List<PresentAttendance>> GetPresentAsync(
    long tenantId,
    DateTime fromDate,
    DateTime toDate);

    Task<List<Attendance>>
    GetByDateRangeAsync(
        DateTime fromDate,
        DateTime toDate,
        long tenantId);

Task<List<Attendance>>
    GetMonthlyAttendanceAsync(
        int month,
        int year,
        long tenantId);

}