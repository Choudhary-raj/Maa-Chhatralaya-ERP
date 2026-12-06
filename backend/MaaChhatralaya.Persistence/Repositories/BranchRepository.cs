using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class BranchRepository : IBranchRepository
{
    private readonly HostelDbContext _context;

    public BranchRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Branch branch)
    {
        await _context.Branches
            .AddAsync(branch);

        await _context.SaveChangesAsync();
    }

    public async Task<Branch?> GetByIdAsync(
        long branchId,
        long tenantId)
    {
        return await _context.Branches
            .FirstOrDefaultAsync(
                x =>
                    x.BranchId == branchId &&
                    x.TenantId == tenantId);
    }

    public async Task<List<Branch>> GetAllAsync(
        long tenantId)
    {
        return await _context.Branches
            .Where(x => x.TenantId == tenantId)
            .ToListAsync();
    }
}