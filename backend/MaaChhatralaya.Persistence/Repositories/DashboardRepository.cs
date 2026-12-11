using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public class DashboardRepository
    : IDashboardRepository
{
    private readonly HostelDbContext _context;

    public DashboardRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task<int> GetTotalStudentsAsync(
        long tenantId)
    {
        return await _context.Students
            .CountAsync(x => x.TenantId == tenantId);
    }

    public async Task<int> GetOccupiedBedsAsync(
        long tenantId)
    {
        return await _context.Beds
            .CountAsync(x =>
                x.TenantId == tenantId &&
                x.IsOccupied);
    }

    public async Task<int> GetVacantBedsAsync(
        long tenantId)
    {
        return await _context.Beds
            .CountAsync(x =>
                x.TenantId == tenantId &&
                !x.IsOccupied);
    }

    public async Task<decimal> GetTotalCollectionAsync(
        long tenantId)
    {
        return await _context.FeeTransactions
            .Where(x => x.TenantId == tenantId)
            .SumAsync(x => x.Amount);
    }

public async Task<int> GetTotalBedsAsync(
    long tenantId)
{
    return await _context.Beds
        .CountAsync(x => x.TenantId == tenantId);
}

public async Task<int> GetOpenComplaintsAsync(
    long tenantId)
{
    return await _context.Complaints
        .CountAsync(x =>
            x.TenantId == tenantId &&
            x.Status == "Open");
}

public async Task<int> GetVisitorsInsideCampusAsync(
    long tenantId)
{
    return await _context.Visitors
        .CountAsync(x =>
            x.TenantId == tenantId &&
            x.IsInsideCampus);
}

public async Task<int> GetTransactionCountAsync(
    long tenantId)
{
    return await _context.FeeTransactions
        .CountAsync(x => x.TenantId == tenantId);
}

public async Task<int> GetTotalComplaintsAsync(
    long tenantId)
{
    return await _context.Complaints
        .CountAsync(x => x.TenantId == tenantId);
}

public async Task<int>
    GetPresentTodayCountAsync(
        long tenantId)
{
    var today = DateTime.UtcNow.Date;

    return await _context.Attendances
        .CountAsync(x =>
            x.TenantId == tenantId &&
            x.AttendanceDate.Date == today &&
            x.IsPresent);
}

public async Task<int>
    GetTotalStudentsForAttendanceAsync(
        long tenantId)
{
    return await _context.Students
        .CountAsync(x => x.TenantId == tenantId);
}

public async Task<decimal>
    GetTotalAssignedAmountAsync(
        long tenantId)
{
    return await _context
        .StudentFeeAssignments
        .Where(x =>
            x.TenantId == tenantId &&
            x.IsActive)
        .SumAsync(x => x.AssignedAmount);
}

public async Task<decimal>
    GetTotalCollectedAmountAsync(
        long tenantId)
{
    return await _context
        .FeeTransactions
        .Where(x => x.TenantId == tenantId)
        .SumAsync(x => x.Amount);
}

public async Task<int>
    GetTotalDefaultersAsync(
        long tenantId)
{
    var assignments =
        await _context
            .StudentFeeAssignments
            .Where(x =>
                x.TenantId == tenantId &&
                x.IsActive)
            .ToListAsync();

    int count = 0;

    foreach (var assignment in assignments)
    {
        var paid =
            await _context
                .FeeTransactions
                .Where(x =>
                    x.TenantId == tenantId &&
                    x.StudentId == assignment.StudentId)
                .SumAsync(x => x.Amount);

        if (paid < assignment.AssignedAmount)
        {
            count++;
        }
    }

    return count;
}


}