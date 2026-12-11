using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class ReportRepository : IReportRepository
{
    private readonly HostelDbContext _context;

    public ReportRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task<List<Student>>
        GetStudentsForReportAsync(
            long tenantId)
    {
        return await _context.Students
            .Where(x => x.TenantId == tenantId)
            .ToListAsync();
    }

    public async Task<int>
        GetTotalBedsAsync(
            long tenantId)
    {
        return await _context.Beds
            .CountAsync(x =>
                x.TenantId == tenantId &&
                x.IsActive);
    }

    public async Task<int>
        GetOccupiedBedsAsync(
            long tenantId)
    {
        return await _context.Beds
            .CountAsync(x =>
                x.TenantId == tenantId &&
                x.IsActive &&
                x.IsOccupied);
    }

    public async Task<decimal>
    GetTotalFeeCollectedAsync(
        long tenantId)
{
    return await _context.FeeTransactions
        .Where(x => x.TenantId == tenantId)
        .SumAsync(x => x.Amount);
}

public async Task<int>
    GetFeeTransactionCountAsync(
        long tenantId)
{
    return await _context.FeeTransactions
        .CountAsync(x =>
            x.TenantId == tenantId);
}

public async Task<int>
    GetTotalComplaintsAsync(
        long tenantId)
{
    return await _context.Complaints
        .CountAsync(x =>
            x.TenantId == tenantId);
}

public async Task<int>
    GetOpenComplaintsAsync(
        long tenantId)
{
    return await _context.Complaints
        .CountAsync(x =>
            x.TenantId == tenantId &&
            x.Status == "Open");
}

public async Task<int>
    GetResolvedComplaintsAsync(
        long tenantId)
{
    return await _context.Complaints
        .CountAsync(x =>
            x.TenantId == tenantId &&
            x.Status == "Resolved");
}

public async Task<int>
    GetTotalStudentsAsync(
        long tenantId)
{
    return await _context.Students
        .CountAsync(x =>
            x.TenantId == tenantId);
}

public async Task<int>
    GetPresentTodayAsync(
        long tenantId)
{
    var today = DateTime.UtcNow.Date;

    return await _context.Attendances
        .CountAsync(x =>
            x.TenantId == tenantId &&
            x.AttendanceDate.Date == today &&
            x.IsPresent);
}

}
