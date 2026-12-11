using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public class FeeStructureRepository
    : IFeeStructureRepository
{
    private readonly HostelDbContext _context;

    public FeeStructureRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        FeeStructure structure)
    {
        await _context
            .FeeStructures
            .AddAsync(structure);
    }

    public async Task SaveChangesAsync()
    {
        await _context
            .SaveChangesAsync();
    }
    public async Task<FeeStructure?> GetActiveAsync(
        long tenantId)
{
    return await _context
        .FeeStructures
        .FirstOrDefaultAsync(
            x => x.IsActive &&
                 x.TenantId == tenantId);
}

public async Task<FeeStructure?> GetByIdAsync(
    long id,
    long tenantId)
{
    return await _context.FeeStructures
        .FirstOrDefaultAsync(x =>
            x.Id == id &&
            x.TenantId == tenantId);
}

public async Task<List<FeeStructure>> GetAllAsync(
    long tenantId)
{
    return await _context.FeeStructures
        .Where(x => x.TenantId == tenantId)
        .OrderBy(x => x.Id)
        .ToListAsync();
}

public Task UpdateAsync(
    FeeStructure structure)
{
    _context.FeeStructures.Update(structure);

    return Task.CompletedTask;
}

public Task DeactivateAsync(
    FeeStructure structure)
{
    structure.IsActive = false;

    _context.FeeStructures.Update(structure);

    return Task.CompletedTask;
}

}