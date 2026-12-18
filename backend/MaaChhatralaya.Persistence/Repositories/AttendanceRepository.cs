using Microsoft.EntityFrameworkCore;
using Npgsql;

using MaaChhatralaya.Application.Common.Exceptions;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Configurations;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class AttendanceRepository
    : IAttendanceRepository
{
    // Created with SQL by the AddAttendanceDailyUniqueness migration: EF cannot model an
    // index on an expression, so it is not part of the model snapshot.
    private const string DailyUniqueIndex = "UX_Attendances_TenantId_StudentId_Date";

    private readonly HostelDbContext _context;

    public AttendanceRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Attendance attendance)
    {
        await _context.Attendances
            .AddAsync(attendance);
    }

    public Task<Attendance?> GetByIdAsync(long attendanceId, long tenantId) =>
        _context.Attendances.SingleOrDefaultAsync(
            x => x.AttendanceId == attendanceId && x.TenantId == tenantId);

    public async Task AddCorrectionAsync(AttendanceCorrection correction) =>
        await _context.Set<AttendanceCorrection>().AddAsync(correction);

    public Task<List<AttendanceCorrection>> GetCorrectionsAsync(long tenantId, long attendanceId) =>
        _context.Set<AttendanceCorrection>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.AttendanceId == attendanceId)
            .OrderBy(x => x.Version)
            .ToListAsync();

    public async Task<List<Attendance>>
        GetByStudentIdAsync(
            long studentId,
            long tenantId,
            long? branchId = null)
    {
        // The filter uses only the branch stored on the record, never the student's current branch.
        // Records without a stored branch (legacy) match no branch filter.
        return await _context.Attendances
            .Where(x =>
                x.StudentId == studentId &&
                x.TenantId == tenantId &&
                (branchId == null || x.BranchId == branchId))
            .OrderByDescending(
                x => x.AttendanceDate)
            .ToListAsync();
    }

    public async Task<List<Attendance>>
        GetByDateAsync(
            DateTime date,
            long tenantId,
            long? branchId = null)
    {
        return await _context.Attendances
            .Where(x =>
                x.AttendanceDate.Date == date.Date &&
                x.TenantId == tenantId &&
                (branchId == null || x.BranchId == branchId))
            .ToListAsync();
    }

    public Task<bool> ExistsForDateAsync(
        long tenantId,
        long studentId,
        DateTime date)
    {
        return _context.Attendances
            .AnyAsync(x =>
                x.TenantId == tenantId &&
                x.StudentId == studentId &&
                x.AttendanceDate.Date == date.Date);
    }

    public async Task SaveChangesAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(IAttendanceRepository.VersionConflictMessage);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: AttendanceCorrectionConfiguration.VersionIndex
            })
        {
            // A concurrent correction produced the same version first.
            throw new BusinessRuleException(IAttendanceRepository.VersionConflictMessage);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: DailyUniqueIndex
            })
        {
            // A concurrent request recorded the same day first.
            throw new BusinessRuleException(IAttendanceRepository.DuplicateMessage);
        }
    }

    public async Task<int> GetTotalStudentsAsync(
    long tenantId)
{
    return await _context.Students
        .CountAsync(x =>
            x.TenantId == tenantId);
}

public async Task<List<PresentAttendance>> GetPresentAsync(
    long tenantId,
    DateTime fromDate,
    DateTime toDate)
{
    var from = fromDate.Date;
    var before = toDate.Date.AddDays(1);

    return await _context.Attendances
        .Where(x =>
            x.TenantId == tenantId &&
            x.IsPresent &&
            x.AttendanceDate >= from &&
            x.AttendanceDate < before)
        .Select(x => new PresentAttendance(
            x.AttendanceDate,
            _context.Students
                .Where(student => student.TenantId == tenantId && student.StudentId == x.StudentId)
                .Join(
                    _context.Branches.Where(branch => branch.TenantId == tenantId),
                    student => student.BranchId,
                    branch => branch.BranchId,
                    (student, branch) => branch.HostelId)
                .FirstOrDefault()))
        .ToListAsync();
}

public async Task<List<Attendance>>
    GetByDateRangeAsync(
        DateTime fromDate,
        DateTime toDate,
        long tenantId,
        long? branchId = null)
{
    return await _context.Attendances
        .Where(x =>
            x.TenantId == tenantId &&
            x.AttendanceDate.Date >= fromDate.Date &&
            x.AttendanceDate.Date <= toDate.Date &&
            (branchId == null || x.BranchId == branchId))
        .ToListAsync();
}

public async Task<List<Attendance>>
    GetMonthlyAttendanceAsync(
        int month,
        int year,
        long tenantId,
        long? branchId = null)
{
    return await _context.Attendances
        .Where(x =>
            x.TenantId == tenantId &&
            x.AttendanceDate.Month == month &&
            x.AttendanceDate.Year == year &&
            (branchId == null || x.BranchId == branchId))
        .ToListAsync();
}

}