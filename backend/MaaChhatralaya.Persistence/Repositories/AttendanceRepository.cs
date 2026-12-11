using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class AttendanceRepository
    : IAttendanceRepository
{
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

    public async Task<List<Attendance>>
        GetByStudentIdAsync(
            long studentId,
            long tenantId)
    {
        return await _context.Attendances
            .Where(x =>
                x.StudentId == studentId &&
                x.TenantId == tenantId)
            .OrderByDescending(
                x => x.AttendanceDate)
            .ToListAsync();
    }

    public async Task<List<Attendance>>
        GetByDateAsync(
            DateTime date,
            long tenantId)
    {
        return await _context.Attendances
            .Where(x =>
                x.AttendanceDate.Date == date.Date &&
                x.TenantId == tenantId)
            .ToListAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task<int> GetTotalStudentsAsync(
    long tenantId)
{
    return await _context.Students
        .CountAsync(x =>
            x.TenantId == tenantId);
}

public async Task<int> GetPresentTodayCountAsync(
    DateTime date,
    long tenantId)
{
    return await _context.Attendances
        .CountAsync(x =>
            x.TenantId == tenantId &&
            x.AttendanceDate.Date == date.Date &&
            x.IsPresent);
}

public async Task<List<Attendance>>
    GetByDateRangeAsync(
        DateTime fromDate,
        DateTime toDate,
        long tenantId)
{
    return await _context.Attendances
        .Where(x =>
            x.TenantId == tenantId &&
            x.AttendanceDate.Date >= fromDate.Date &&
            x.AttendanceDate.Date <= toDate.Date)
        .ToListAsync();
}

public async Task<List<Attendance>>
    GetMonthlyAttendanceAsync(
        int month,
        int year,
        long tenantId)
{
    return await _context.Attendances
        .Where(x =>
            x.TenantId == tenantId &&
            x.AttendanceDate.Month == month &&
            x.AttendanceDate.Year == year)
        .ToListAsync();
}

}