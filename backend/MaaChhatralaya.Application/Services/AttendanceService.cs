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
    private readonly IBranchRepository _branchRepository;
    private readonly IHostelRepository _hostelRepository;
    private readonly TimeProvider _clock;
    private readonly IHostelCalendar _calendar;

    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditLogService _auditLogService;

    public AttendanceService(
        IAttendanceRepository repository,
        IStudentRepository studentRepository,
        ICurrentUserService currentUserService,
        IAuditLogService auditLogService,
        IBranchRepository branchRepository,
        IHostelRepository hostelRepository,
        TimeProvider clock,
        IHostelCalendar calendar)
    {
        _calendar = calendar;
        _branchRepository = branchRepository;
        _hostelRepository = hostelRepository;
        _clock = clock;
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

        var branch =
            await _branchRepository.GetByIdAsync(
                student.BranchId,
                tenantId);
        var hostel = branch?.HostelId is long hostelId
            ? await _hostelRepository.GetByIdAsync(hostelId, tenantId)
            : null;

        if (hostel is not { IsActive: true })
        {
            throw new BusinessRuleException(
                "Attendance requires the student's branch to be linked to an active hostel.");
        }

        attendance.TenantId =
            tenantId;

        // One instant for both, so the date and the UTC timestamp cannot disagree.
        var now = _clock.GetUtcNow();

        attendance.AttendanceDate =
            HostelTimeZone.LocalDate(now, hostel.TimeZone);

        attendance.CreatedAt =
            now.UtcDateTime;

        if (await _repository.ExistsForDateAsync(
                tenantId,
                attendance.StudentId,
                attendance.AttendanceDate))
        {
            throw new BusinessRuleException(IAttendanceRepository.DuplicateMessage);
        }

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
    var totalStudents =
        await _repository
            .GetTotalStudentsAsync(
                _currentUserService.TenantId);

    var presentToday =
        await _calendar.CountPresentTodayAsync(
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
        int? requestedMonth,
        int? requestedYear)
{
    var today = requestedMonth is null || requestedYear is null
        ? await _calendar.GetTenantTodayAsync(_currentUserService.TenantId)
        : default;
    var month = requestedMonth ?? today.Month;
    var year = requestedYear ?? today.Year;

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