using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class AuditLogRepository
    : IAuditLogRepository
{
    private readonly HostelDbContext _context;

    public AuditLogRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        AuditLog auditLog)
    {
        await _context.AuditLogs
            .AddAsync(auditLog);
    }

    public async Task<List<AuditLog>>
        GetRecentAsync(
            long tenantId)
    {
        return await _context.AuditLogs
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(100)
            .ToListAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}