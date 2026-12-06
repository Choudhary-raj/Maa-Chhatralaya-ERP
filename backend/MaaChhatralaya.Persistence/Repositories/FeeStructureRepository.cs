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
    public async Task<FeeStructure?> GetActiveAsync()
{
    return await _context
        .FeeStructures
        .FirstOrDefaultAsync(
            x => x.IsActive);
}
}