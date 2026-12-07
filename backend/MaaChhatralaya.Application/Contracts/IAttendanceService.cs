using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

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
}