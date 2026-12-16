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

    public Task<bool> MainBranchExistsAsync(
        long hostelId,
        long tenantId)
    {
        return _context.Branches
            .IgnoreQueryFilters()
            .AnyAsync(branch =>
                branch.TenantId == tenantId &&
                branch.HostelId == hostelId &&
                branch.IsMainBranch);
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

    public Task<Branch?> GetByIdForUpdateAsync(
        long branchId,
        long tenantId)
    {
        return _context.Branches
            .FromSqlInterpolated(
                $"SELECT * FROM public.branches WHERE \"BranchId\" = {branchId} AND \"TenantId\" = {tenantId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync();
    }

    public Task<bool> HasOtherActiveBranchAsync(
        long hostelId,
        long tenantId,
        long excludingBranchId)
    {
        return _context.Branches.AnyAsync(branch =>
            branch.TenantId == tenantId &&
            branch.HostelId == hostelId &&
            branch.BranchId != excludingBranchId &&
            branch.IsActive);
    }

    public async Task<bool> DeactivateAsync(
        long branchId,
        long tenantId)
    {
        var updated = await _context.Branches
            .Where(branch =>
                branch.BranchId == branchId &&
                branch.TenantId == tenantId &&
                branch.IsActive)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(branch => branch.IsActive, false));

        return updated > 0;
    }

    public async Task<bool> ReactivateAsync(
        long branchId,
        long tenantId)
    {
        // Only IsActive changes, so the Main Branch identity trigger
        // (IsMainBranch, HostelId) is never fired.
        var updated = await _context.Branches
            .Where(branch =>
                branch.BranchId == branchId &&
                branch.TenantId == tenantId &&
                !branch.IsActive)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(branch => branch.IsActive, true));

        return updated > 0;
    }

    public Task<int> CountInactiveByHostelAsync(
        long hostelId,
        long tenantId)
    {
        return _context.Branches
            .IgnoreQueryFilters()
            .CountAsync(branch =>
                branch.TenantId == tenantId &&
                branch.HostelId == hostelId &&
                !branch.IsActive);
    }

    public async Task<List<Branch>> GetAllAsync(
        long tenantId)
    {
        return await _context.Branches
            .Where(x => x.TenantId == tenantId)
            .ToListAsync();
    }

    public async Task<List<long>> DeactivateActiveByHostelAsync(
        long hostelId,
        long tenantId)
    {
        // Callers hold the parent hostel row lock, so no branch can be
        // created or activated under this hostel between these statements.
        var branchIds = await _context.Branches
            .Where(x => x.TenantId == tenantId &&
                        x.HostelId == hostelId &&
                        x.IsActive)
            .OrderBy(x => x.BranchId)
            .Select(x => x.BranchId)
            .ToListAsync();

        if (branchIds.Count > 0)
        {
            await _context.Branches
                .Where(x => x.TenantId == tenantId &&
                            branchIds.Contains(x.BranchId))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.IsActive, false));
        }

        return branchIds;
    }

    public async Task<List<long>> LockByHostelAsync(
        long hostelId,
        long tenantId)
    {
        var branches = await _context.Branches
            .FromSqlInterpolated(
                $"SELECT * FROM public.branches WHERE \"HostelId\" = {hostelId} AND \"TenantId\" = {tenantId} ORDER BY \"BranchId\" FOR UPDATE")
            .AsNoTracking()
            .ToListAsync();

        return branches
            .Select(branch => branch.BranchId)
            .OrderBy(branchId => branchId)
            .ToList();
    }
}