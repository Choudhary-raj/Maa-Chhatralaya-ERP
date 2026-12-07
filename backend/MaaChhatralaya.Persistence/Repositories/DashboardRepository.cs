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


}