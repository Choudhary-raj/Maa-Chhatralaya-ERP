using Microsoft.EntityFrameworkCore;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class RecoveryCaseRepository
    : IRecoveryCaseRepository
{
    private readonly HostelDbContext _context;

    public RecoveryCaseRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        RecoveryCase recoveryCase)
    {
        await _context.RecoveryCases
            .AddAsync(recoveryCase);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
public async Task<List<RecoveryCase>>
    GetAllAsync(
        long tenantId)
{
    return await _context
        .RecoveryCases
        .Where(x =>
            x.TenantId == tenantId)
        .ToListAsync();
}

public async Task<List<RecoveryCase>>
    GetAllAsync()
{
    return await _context
        .RecoveryCases
        .ToListAsync();
}

public async Task<RecoveryCase?>
    GetByIdAsync(
        long id,
        long tenantId)
{
    return await _context
        .RecoveryCases
        .FirstOrDefaultAsync(x =>
            x.Id == id &&
            x.TenantId == tenantId);
}




}