using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public class WingRepository : IWingRepository
{
    internal const string NameIndex =
        "UX_Wings_TenantId_BranchId_NormalizedWingName";

    internal const string CodeIndex =
        "UX_Wings_TenantId_BranchId_WingCode";

    private readonly HostelDbContext _context;

    public WingRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Wing wing)
    {
        await _context.Wings
            .AddAsync(wing);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (TranslateConflict(exception) is { } conflict)
        {
            throw conflict;
        }
    }

    public Task<Wing?> GetByIdAsync(
        long wingId,
        long tenantId,
        long? branchId = null)
    {
        var query = _context.Wings
            .AsNoTracking()
            .Where(wing =>
                wing.WingId == wingId &&
                wing.TenantId == tenantId);

        if (branchId.HasValue)
        {
            query = query.Where(wing =>
                wing.BranchId == branchId.Value);
        }

        return query.FirstOrDefaultAsync();
    }

    public Task<Wing?> GetByIdForUpdateAsync(
        long wingId,
        long tenantId)
    {
        return _context.Wings
            .FromSqlInterpolated(
                $"SELECT * FROM \"Wings\" WHERE \"WingId\" = {wingId} AND \"TenantId\" = {tenantId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync();
    }

    public Task<List<Wing>> ListByBranchAsync(
        long tenantId,
        long branchId,
        bool includeInactive = false)
    {
        var query = _context.Wings
            .Where(wing =>
                wing.TenantId == tenantId &&
                wing.BranchId == branchId);

        if (!includeInactive)
        {
            query = query.Where(wing => wing.IsActive);
        }

        return query
            .OrderBy(wing => wing.WingName)
            .ThenBy(wing => wing.WingId)
            .ToListAsync();
    }

    public Task<bool> NameExistsAsync(
        long tenantId,
        long branchId,
        string normalizedName,
        long? excludingWingId = null)
    {
        var query = _context.Wings
            .IgnoreQueryFilters()
            .Where(wing =>
                wing.TenantId == tenantId &&
                wing.BranchId == branchId &&
                EF.Property<string>(wing, "NormalizedWingName") ==
                normalizedName);

        if (excludingWingId.HasValue)
        {
            query = query.Where(wing =>
                wing.WingId != excludingWingId.Value);
        }

        return query.AnyAsync();
    }

    public Task<bool> WingCodeExistsAsync(
        long tenantId,
        long branchId,
        string? wingCode,
        long? excludingWingId = null)
    {
        if (string.IsNullOrEmpty(wingCode))
        {
            return Task.FromResult(false);
        }

        var query = _context.Wings
            .IgnoreQueryFilters()
            .Where(wing =>
                wing.TenantId == tenantId &&
                wing.BranchId == branchId &&
                wing.WingCode == wingCode);

        if (excludingWingId.HasValue)
        {
            query = query.Where(wing =>
                wing.WingId != excludingWingId.Value);
        }

        return query.AnyAsync();
    }

    public async Task<bool> UpdateAsync(
        Wing wing,
        long tenantId)
    {
        try
        {
            var updated = await _context.Wings
                .Where(x => x.WingId == wing.WingId &&
                            x.TenantId == tenantId &&
                            x.BranchId == wing.BranchId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.WingName, wing.WingName)
                    .SetProperty(x => x.WingCode, wing.WingCode));

            return updated > 0;
        }
        catch (Exception exception)
            when (TranslateConflict(exception) is { } conflict)
        {
            throw conflict;
        }
    }

    public async Task<bool> DeactivateAsync(
        long wingId,
        long tenantId)
    {
        var updated = await _context.Wings
            .Where(x => x.WingId == wingId &&
                        x.TenantId == tenantId &&
                        x.IsActive)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsActive, false));

        return updated > 0;
    }

    public async Task<bool> ReactivateAsync(
        long wingId,
        long tenantId)
    {
        var updated = await _context.Wings
            .Where(x => x.WingId == wingId &&
                        x.TenantId == tenantId &&
                        !x.IsActive)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsActive, true));

        return updated > 0;
    }

    public Task<int> CountActiveFloorsAsync(
        long wingId,
        long tenantId)
    {
        return _context.Floors
            .CountAsync(floor =>
                floor.TenantId == tenantId &&
                floor.WingId == wingId &&
                floor.IsActive);
    }

    public Task<int> CountActiveByBranchAsync(
        long branchId,
        long tenantId)
    {
        return _context.Wings
            .CountAsync(wing =>
                wing.TenantId == tenantId &&
                wing.BranchId == branchId &&
                wing.IsActive);
    }

    private static Exception? TranslateConflict(Exception exception) =>
        UniqueViolation.GetConstraintName(exception) switch
        {
            NameIndex => StructureDuplicates.WingName(),
            CodeIndex => StructureDuplicates.WingCode(),
            _ => null
        };
}
