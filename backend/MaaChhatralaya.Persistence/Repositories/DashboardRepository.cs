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

    public async Task<int> GetTotalStudentsAsync()
    {
        return await _context.Students.CountAsync();
    }

    public async Task<int> GetOccupiedBedsAsync()
    {
        return await _context.Beds
            .CountAsync(x => x.IsOccupied);
    }

    public async Task<int> GetVacantBedsAsync()
    {
        return await _context.Beds
            .CountAsync(x => !x.IsOccupied);
    }

    public async Task<decimal> GetTotalCollectionAsync()
    {
        return await _context.FeeTransactions
            .SumAsync(x => x.Amount);
    }
public async Task<int> GetTotalBedsAsync()
{
    return await _context.Beds.CountAsync();
}

public async Task<int> GetOpenComplaintsAsync()
{
    return await _context.Complaints
        .CountAsync(x => x.Status == "Open");
}

public async Task<int> GetVisitorsInsideCampusAsync()
{
    return await _context.Visitors
        .CountAsync(x => x.IsInsideCampus);
}

public async Task<int> GetTransactionCountAsync()
{
    return await _context.FeeTransactions
        .CountAsync();
}

public async Task<int> GetTotalComplaintsAsync()
{
    return await _context.Complaints
        .CountAsync();
}

public async Task<int>
    GetPresentTodayCountAsync()
{
    var today = DateTime.UtcNow.Date;

    return await _context.Attendances
        .CountAsync(x =>
            x.AttendanceDate.Date == today &&
            x.IsPresent);
}

public async Task<int>
    GetTotalStudentsForAttendanceAsync()
{
    return await _context.Students
        .CountAsync();
}

public async Task<decimal>
    GetTotalAssignedAmountAsync()
{
    return await _context
        .StudentFeeAssignments
        .Where(x => x.IsActive)
        .SumAsync(x => x.AssignedAmount);
}

public async Task<decimal>
    GetTotalCollectedAmountAsync()
{
    return await _context
        .FeeTransactions
        .SumAsync(x => x.Amount);
}

public async Task<int>
    GetTotalDefaultersAsync()
{
    var assignments =
        await _context
            .StudentFeeAssignments
            .Where(x => x.IsActive)
            .ToListAsync();

    int count = 0;

    foreach (var assignment in assignments)
    {
        var paid =
            await _context
                .FeeTransactions
                .Where(x =>
                    x.StudentId ==
                    assignment.StudentId)
                .SumAsync(x => x.Amount);

        if (paid < assignment.AssignedAmount)
        {
            count++;
        }
    }

    return count;
}


}