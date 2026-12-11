using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class VisitorRepository
    : IVisitorRepository
{
    private readonly HostelDbContext _context;

    public VisitorRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Visitor visitor)
    {
        await _context.Visitors
            .AddAsync(visitor);
    }

    public async Task<Visitor?> GetByIdAsync(
        long visitorId,
        long tenantId)
    {
        return await _context.Visitors
            .FirstOrDefaultAsync(x =>
                x.VisitorId == visitorId &&
                x.TenantId == tenantId);
    }

    public async Task<List<Visitor>>
        GetByStudentIdAsync(
            long studentId,
            long tenantId)
    {
        return await _context.Visitors
            .Where(x =>
                x.StudentId == studentId &&
                x.TenantId == tenantId)
            .OrderByDescending(
                x => x.EntryTime)
            .ToListAsync();
    }

    public Task UpdateAsync(
        Visitor visitor)
    {
        _context.Visitors.Update(visitor);

        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}