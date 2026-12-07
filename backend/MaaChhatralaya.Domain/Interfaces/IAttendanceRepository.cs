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
}