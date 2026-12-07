using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class AttendanceService
    : IAttendanceService
{
    private readonly IAttendanceRepository _repository;

    private readonly ICurrentUserService _currentUserService;

    public AttendanceService(
        IAttendanceRepository repository,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _currentUserService = currentUserService;
    }

    public async Task MarkAttendanceAsync(
        Attendance attendance)
    {
        attendance.TenantId =
            _currentUserService.TenantId;

        attendance.AttendanceDate =
            DateTime.UtcNow.Date;

        attendance.CreatedAt =
            DateTime.UtcNow;

        await _repository.AddAsync(
            attendance);

        await _repository.SaveChangesAsync();
    }

    public async Task<List<Attendance>>
        GetByStudentIdAsync(
            long studentId)
    {
        return await _repository
            .GetByStudentIdAsync(
                studentId,
                _currentUserService.TenantId);
    }

    public async Task<List<Attendance>>
        GetByDateAsync(
            DateTime date)
    {
        return await _repository
            .GetByDateAsync(
                date,
                _currentUserService.TenantId);
    }
}