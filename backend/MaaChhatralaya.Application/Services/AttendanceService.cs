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
    private readonly IUnitOfWork _unitOfWork;

    public AttendanceService(
        IAttendanceRepository repository,
        IStudentRepository studentRepository,
        ICurrentUserService currentUserService,
        IAuditLogService auditLogService,
        IBranchRepository branchRepository,
        IHostelRepository hostelRepository,
        TimeProvider clock,
        IHostelCalendar calendar,
        IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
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

        // An inactive student gets no new record. Checked before anything is written; history is untouched.
        if (!student.IsActive)
        {
            throw new BusinessRuleException(
                "Attendance cannot be marked for an inactive student.");
        }

        var (branch, hostel) = await RequireMarkingContextAsync(student.BranchId, tenantId);

        attendance.TenantId =
            tenantId;

        // The branch the student belongs to now, kept on the record; a later transfer never changes it.
        attendance.BranchId =
            branch.BranchId;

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

    /// <summary>Marking needs an active branch linked to an active hostel; single and bulk marking share this.</summary>
    private async Task<(Branch Branch, Hostel Hostel)> RequireMarkingContextAsync(long branchId, long tenantId)
    {
        var branch = await _branchRepository.GetByIdAsync(branchId, tenantId);
        var hostel = branch?.HostelId is long hostelId
            ? await _hostelRepository.GetByIdAsync(hostelId, tenantId)
            : null;

        if (branch is not { IsActive: true } || hostel is not { IsActive: true })
        {
            throw new BusinessRuleException(
                "Attendance requires the student's branch to be linked to an active hostel.");
        }

        return (branch, hostel);
    }

    public async Task<BulkMarkAttendanceResultDto> MarkBulkAsync(BulkMarkAttendanceRequest request)
    {
        var tenantId = GetTenantId();
        var entries = request.Entries ?? [];
        if (entries.Count == 0 || entries.Count > BulkMarkAttendanceRequest.MaxEntries)
        {
            throw new BusinessRuleException(
                $"A batch needs between 1 and {BulkMarkAttendanceRequest.MaxEntries} students.");
        }

        if (entries.Any(entry => entry.IsPresent is null))
        {
            throw new BusinessRuleException("Every student needs an explicit Present or Absent status.");
        }

        var duplicates = entries.GroupBy(entry => entry.StudentId).Where(group => group.Count() > 1)
            .Select(group => group.Key).Order().ToList();
        if (duplicates.Count > 0)
        {
            throw new BusinessRuleException(
                $"The batch lists a student more than once: {string.Join(", ", duplicates)}.");
        }

        var result = new BulkMarkAttendanceResultDto { BranchId = request.BranchId };
        // All or nothing: a refused student, a duplicate day or a failed audit entry rolls the whole batch back.
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            result = new BulkMarkAttendanceResultDto { BranchId = request.BranchId };
            // A foreign or missing branch is 404; inactive branches and hostels are refused like single marking.
            await EnsureBranchFilterAsync(request.BranchId);
            var (_, hostel) = await RequireMarkingContextAsync(request.BranchId, tenantId);

            var now = _clock.GetUtcNow();
            var date = HostelTimeZone.LocalDate(now, hostel.TimeZone);
            result.Date = date;

            var students = (await _studentRepository.GetAllAsync(tenantId))
                .ToDictionary(student => student.StudentId);
            foreach (var entry in entries)
            {
                if (!students.TryGetValue(entry.StudentId, out var student))
                {
                    throw new NotFoundException($"Student {entry.StudentId} not found.");
                }

                if (!student.IsActive)
                {
                    throw new BusinessRuleException(
                        $"Attendance cannot be marked for an inactive student ({student.StudentId}).");
                }

                if (student.BranchId != request.BranchId)
                {
                    throw new BusinessRuleException(
                        $"Student {student.StudentId} does not belong to branch {request.BranchId}.");
                }
            }

            var alreadyMarked = (await _repository.GetByDateRangeAsync(date, date, tenantId))
                .Select(record => record.StudentId).ToHashSet();
            var marked = entries.Where(entry => alreadyMarked.Contains(entry.StudentId))
                .Select(entry => entry.StudentId).Order().ToList();
            if (marked.Count > 0)
            {
                throw new BusinessRuleException(
                    $"{IAttendanceRepository.DuplicateMessage} Already marked: {string.Join(", ", marked)}.");
            }

            // A fixed order keeps overlapping concurrent batches from waiting on each other in a cycle.
            var records = entries.OrderBy(entry => entry.StudentId).Select(entry => new Attendance
            {
                TenantId = tenantId,
                StudentId = entry.StudentId,
                BranchId = request.BranchId,
                IsPresent = entry.IsPresent!.Value,
                Remarks = entry.Remarks ?? string.Empty,
                AttendanceDate = date,
                CreatedAt = now.UtcDateTime
            }).ToList();
            foreach (var record in records)
            {
                await _repository.AddAsync(record);
            }

            await _repository.SaveChangesAsync();
            foreach (var record in records)
            {
                await _auditLogService.LogAsync(
                    "Attendance",
                    "Mark",
                    "Attendance",
                    record.AttendanceId,
                    $"Attendance marked for student {record.StudentId} as {(record.IsPresent ? "present" : "absent")}.");
            }

            result.MarkedCount = records.Count;
            result.PresentCount = records.Count(record => record.IsPresent);
            result.AbsentCount = records.Count - result.PresentCount;
            result.AttendanceIds = records.Select(record => record.AttendanceId).ToList();
        });

        return result;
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
            long studentId,
            long? branchId = null)
    {
        await EnsureBranchFilterAsync(branchId);

        return await _repository
            .GetByStudentIdAsync(
                studentId,
                _currentUserService.TenantId,
                branchId);
    }

    public async Task<List<Attendance>>
        GetByDateAsync(
            DateTime date,
            long? branchId = null)
    {
        await EnsureBranchFilterAsync(branchId);

        return await _repository
            .GetByDateAsync(
                date,
                _currentUserService.TenantId,
                branchId);
    }

    /// <summary>
    /// A branch filter must name a branch of the caller's tenant, active or not (history is kept).
    /// A foreign and a missing branch look the same.
    /// </summary>
    private async Task<Branch?> EnsureBranchFilterAsync(long? branchId)
    {
        if (branchId is null)
        {
            return null;
        }

        return await _branchRepository.GetByIdAsync(
                branchId.Value, _currentUserService.TenantId)
            ?? throw new NotFoundException("Branch not found.");
    }

    public async Task<BranchAttendanceSummaryDto> GetBranchSummaryAsync(long branchId)
    {
        var branch = (await EnsureBranchFilterAsync(branchId))!;
        var today = await GetBranchTodayAsync(branch);
        var records = await _repository.GetByDateRangeAsync(
            today, today, _currentUserService.TenantId, branchId);

        var summary = new BranchAttendanceSummaryDto { Date = today };
        Fill(summary, branchId, records);
        return summary;
    }

    public async Task<BranchAttendanceRangeDto> GetBranchRangeAsync(
        long branchId, DateTime fromDate, DateTime toDate)
    {
        await EnsureBranchFilterAsync(branchId);
        var records = await _repository.GetByDateRangeAsync(
            fromDate, toDate, _currentUserService.TenantId, branchId);

        var range = new BranchAttendanceRangeDto { FromDate = fromDate.Date, ToDate = toDate.Date };
        Fill(range, branchId, records);
        return range;
    }

    public async Task<List<BranchAttendanceDailyDto>> GetBranchMonthlyAsync(
        long branchId, int? requestedMonth, int? requestedYear)
    {
        var branch = (await EnsureBranchFilterAsync(branchId))!;
        var month = requestedMonth;
        var year = requestedYear;
        if (month is null || year is null)
        {
            var today = await GetBranchTodayAsync(branch);
            month ??= today.Month;
            year ??= today.Year;
        }

        var records = await _repository.GetMonthlyAttendanceAsync(
            month.Value, year.Value, _currentUserService.TenantId, branchId);

        return records
            .GroupBy(record => record.AttendanceDate.Date)
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                var day = new BranchAttendanceDailyDto { Date = group.Key };
                Fill(day, branchId, group.ToList());
                return day;
            })
            .ToList();
    }

    public async Task<PendingAttendanceDto> GetPendingAsync(long branchId)
    {
        var tenantId = _currentUserService.TenantId;
        var branch = (await EnsureBranchFilterAsync(branchId))!;
        var hostel = branch.HostelId is long hostelId
            ? await _hostelRepository.GetByIdAsync(hostelId, tenantId)
            : null;
        // The same precondition as marking: nobody could mark attendance for this branch otherwise.
        if (!branch.IsActive || hostel is not { IsActive: true })
        {
            throw new BusinessRuleException(
                "Pending attendance requires an active branch linked to an active hostel.");
        }

        var today = HostelTimeZone.LocalDate(_clock.GetUtcNow(), hostel.TimeZone);
        // Eligible: active students whose current branch is this one. A record of any branch for the date
        // (for example one marked just before a transfer) counts as marked: one record per student per day.
        var eligible = (await _studentRepository.GetAllAsync(tenantId))
            .Where(student => student.IsActive && student.BranchId == branchId)
            .OrderBy(student => student.StudentCode, StringComparer.Ordinal)
            .ToList();
        var marked = (await _repository.GetByDateRangeAsync(today, today, tenantId))
            .Select(record => record.StudentId)
            .ToHashSet();
        var pending = eligible.Where(student => !marked.Contains(student.StudentId)).ToList();

        return new PendingAttendanceDto
        {
            BranchId = branchId,
            Date = today,
            TimeZone = hostel.TimeZone,
            EligibleStudents = eligible.Count,
            MarkedCount = eligible.Count - pending.Count,
            PendingCount = pending.Count,
            Students = pending.Select(student => new PendingAttendanceStudentDto
            {
                StudentId = student.StudentId,
                StudentCode = student.StudentCode,
                FullName = student.FullName,
                RoomId = student.RoomId,
                BedId = student.BedId
            }).ToList()
        };
    }

    public async Task<HostelAttendanceBreakdownDto> GetHostelBreakdownAsync(
        long hostelId, DateTime? fromDate, DateTime? toDate)
    {
        var tenantId = _currentUserService.TenantId;
        // Active or not: a hostel's history stays readable. A foreign and a missing hostel look the same.
        var hostel = await _hostelRepository.GetByIdAsync(hostelId, tenantId)
            ?? throw new NotFoundException("Hostel not found.");
        var from = fromDate?.Date ?? HostelTimeZone.LocalDate(_clock.GetUtcNow(), hostel.TimeZone);
        var to = toDate?.Date ?? from;

        // The hostel's branches, active or not, as they are linked now. Records are matched by their stored
        // BranchId only: a student's current branch is never used, and records without a branch match none.
        var branches = (await _branchRepository.GetAllAsync(tenantId))
            .Where(branch => branch.HostelId == hostelId)
            .OrderBy(branch => branch.BranchId)
            .ToList();
        var branchIds = branches.Select(branch => branch.BranchId).ToHashSet();
        var records = (await _repository.GetByDateRangeAsync(from, to, tenantId))
            .Where(record => record.BranchId is long id && branchIds.Contains(id))
            .ToLookup(record => record.BranchId!.Value);

        var breakdown = new HostelAttendanceBreakdownDto
        {
            HostelId = hostelId, TimeZone = hostel.TimeZone, FromDate = from, ToDate = to
        };
        foreach (var branch in branches)
        {
            var entry = new HostelBranchAttendanceDto { BranchName = branch.BranchName, IsActive = branch.IsActive };
            Fill(entry, branch.BranchId, records[branch.BranchId].ToList());
            breakdown.Branches.Add(entry);
        }

        var present = breakdown.Branches.Sum(item => item.PresentCount);
        var total = breakdown.Branches.Sum(item => item.TotalMarked);
        breakdown.Combined = new HostelAttendanceCombinedDto
        {
            PresentCount = present,
            AbsentCount = total - present,
            TotalMarked = total,
            MarkedAttendancePercentage = total == 0 ? null : Math.Round((decimal)present / total * 100, 2)
        };
        return breakdown;
    }

    /// <summary>
    /// The branch's current date, in the time zone of its linked hostel (active or not, so history stays
    /// readable). A branch without a hostel has no time zone, and none is assumed: the caller must give
    /// an explicit date instead.
    /// </summary>
    private async Task<DateTime> GetBranchTodayAsync(Branch branch)
    {
        var hostel = branch.HostelId is long hostelId
            ? await _hostelRepository.GetByIdAsync(hostelId, _currentUserService.TenantId)
            : null;
        if (hostel is null)
        {
            throw new BusinessRuleException(
                "The branch is not linked to a hostel, so its current date cannot be determined. " +
                "Link the branch to a hostel, or request an explicit date range or month and year.");
        }

        return HostelTimeZone.LocalDate(_clock.GetUtcNow(), hostel.TimeZone);
    }

    /// <summary>Marked records only: present, absent, total, and present / total as a percentage (null if none).</summary>
    private static void Fill(
        BranchAttendanceFiguresDto figures, long branchId, IReadOnlyCollection<Attendance> records)
    {
        figures.BranchId = branchId;
        figures.PresentCount = records.Count(record => record.IsPresent);
        figures.AbsentCount = records.Count - figures.PresentCount;
        figures.TotalMarked = records.Count;
        figures.MarkedAttendancePercentage = records.Count == 0
            ? null
            : Math.Round((decimal)figures.PresentCount / records.Count * 100, 2);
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