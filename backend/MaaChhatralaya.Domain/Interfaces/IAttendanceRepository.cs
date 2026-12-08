using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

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

Task<int> GetPresentTodayCountAsync(
    DateTime date,
    long tenantId);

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