using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public sealed record PresentAttendance(DateTime AttendanceDate, long? HostelId);

public interface IAttendanceRepository
{
    const string DuplicateMessage =
        "Attendance has already been marked for this student on this date.";

    Task AddAsync(
        Attendance attendance);

    Task<List<Attendance>>
        GetByStudentIdAsync(
            long studentId,
            long tenantId,
            long? branchId = null);

    Task<List<Attendance>>
        GetByDateAsync(
            DateTime date,
            long tenantId,
            long? branchId = null);

    const string VersionConflictMessage =
        "The attendance record has changed since it was read. Reload it and try again.";

    Task<Attendance?> GetByIdAsync(long attendanceId, long tenantId);

    Task AddCorrectionAsync(AttendanceCorrection correction);

    Task<List<AttendanceCorrection>> GetCorrectionsAsync(long tenantId, long attendanceId);

    /// <summary>Whether the student already has a record for this calendar date.</summary>
    Task<bool> ExistsForDateAsync(
        long tenantId,
        long studentId,
        DateTime date);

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
        long tenantId,
        long? branchId = null);

Task<List<Attendance>>
    GetMonthlyAttendanceAsync(
        int month,
        int year,
        long tenantId,
        long? branchId = null);

}