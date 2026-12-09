using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Attendance;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class AttendanceService
    : IAttendanceService
{
    private readonly IAttendanceRepository _repository;
    private readonly IStudentRepository _studentRepository;

    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditLogService _auditLogService;

    public AttendanceService(
        IAttendanceRepository repository,
        IStudentRepository studentRepository,
        ICurrentUserService currentUserService,
        IAuditLogService auditLogService)
    {
        _repository = repository;
        _studentRepository = studentRepository;
        _currentUserService = currentUserService;
        _auditLogService = auditLogService;
    }

    public async Task MarkAttendanceAsync(
        Attendance attendance)
    {
        var tenantId = GetTenantId();
        var student =
            await _studentRepository.GetByIdAsync(
                attendance.StudentId,
                tenantId);

        if (student is null)
        {
            throw new NotFoundException(
                "Student not found.");
        }

        attendance.TenantId =
            tenantId;

        attendance.AttendanceDate =
            DateTime.UtcNow.Date;

        attendance.CreatedAt =
            DateTime.UtcNow;

        await _repository.AddAsync(
            attendance);

        await _repository.SaveChangesAsync();

        await _auditLogService.LogAsync(
            "Attendance",
            "Mark",
            "Attendance",
            attendance.AttendanceId,
            $"Attendance marked for student {attendance.StudentId} as {(attendance.IsPresent ? "present" : "absent")}.");
    }

    private long GetTenantId()
    {
        var tenantId = _currentUserService.TenantId;

        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        return tenantId;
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

    public async Task<AttendanceAnalyticsDto>
    GetAnalyticsSummaryAsync()
{
    var today = DateTime.UtcNow.Date;

    var totalStudents =
        await _repository
            .GetTotalStudentsAsync(
                _currentUserService.TenantId);

    var presentToday =
        await _repository
            .GetPresentTodayCountAsync(
                today,
                _currentUserService.TenantId);

    var absentToday =
        totalStudents - presentToday;

    decimal attendancePercentage = 0;

    if (totalStudents > 0)
    {
        attendancePercentage =
            Math.Round(
                ((decimal)presentToday /
                 totalStudents) * 100,
                2);
    }

    return new AttendanceAnalyticsDto
    {
        TotalStudents =
            totalStudents,

        PresentToday =
            presentToday,

        AbsentToday =
            absentToday,

        AttendancePercentage =
            attendancePercentage
    };
}

public async Task<AttendanceRangeAnalyticsDto>
    GetRangeAnalyticsAsync(
        DateTime fromDate,
        DateTime toDate)
{
    var records =
        await _repository
            .GetByDateRangeAsync(
                fromDate,
                toDate,
                _currentUserService.TenantId);

    var totalStudents =
        await _repository
            .GetTotalStudentsAsync(
                _currentUserService.TenantId);

    if (!records.Any() || totalStudents == 0)
    {
        return new AttendanceRangeAnalyticsDto();
    }

    var groupedByDate =
        records.GroupBy(
            x => x.AttendanceDate.Date);

    var percentages =
        groupedByDate.Select(g =>
            ((decimal)g.Count(x => x.IsPresent)
                / totalStudents) * 100)
        .ToList();

    return new AttendanceRangeAnalyticsDto
    {
        AverageAttendancePercentage =
            Math.Round(
                percentages.Average(),
                2),

        HighestAttendancePercentage =
            Math.Round(
                percentages.Max(),
                2),

        LowestAttendancePercentage =
            Math.Round(
                percentages.Min(),
                2)
    };
}

public async Task<List<AttendanceDailyTrendDto>>
    GetMonthlyTrendAsync(
        int month,
        int year)
{
    var totalStudents =
        await _repository
            .GetTotalStudentsAsync(
                _currentUserService.TenantId);

    if (totalStudents == 0)
    {
        return new List<AttendanceDailyTrendDto>();
    }

    var records =
        await _repository
            .GetMonthlyAttendanceAsync(
                month,
                year,
                _currentUserService.TenantId);

    return records
        .GroupBy(x => x.AttendanceDate.Date)
        .Select(g =>
            new AttendanceDailyTrendDto
            {
                Date = g.Key,

                AttendancePercentage =
                    Math.Round(
                        ((decimal)g.Count(x => x.IsPresent)
                            / totalStudents) * 100,
                        2)
            })
        .OrderBy(x => x.Date)
        .ToList();
}

}