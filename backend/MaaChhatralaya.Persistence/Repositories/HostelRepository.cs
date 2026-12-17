using MaaChhatralaya.Application.Common.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class HostelRepository : IHostelRepository
{
    private readonly HostelDbContext _context;

    public HostelRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Hostel hostel)
    {
        await _context.Hostels
            .AddAsync(hostel);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (IsHostelNameConflict(exception))
        {
            throw DuplicateHostelNameException();
        }
    }

    public Task<bool> NameExistsAsync(
        long tenantId,
        string normalizedName,
        long? excludingHostelId = null)
    {
        var query = _context.Hostels
            .IgnoreQueryFilters()
            .Where(hostel =>
                hostel.TenantId == tenantId &&
                EF.Property<string>(hostel, "NormalizedHostelName") ==
                normalizedName);

        if (excludingHostelId.HasValue)
        {
            query = query.Where(hostel =>
                hostel.HostelId != excludingHostelId.Value);
        }

        return query.AnyAsync();
    }

    public Task<bool> HostelCodeExistsAsync(
        long tenantId,
        string hostelCode,
        long? excludingHostelId = null)
    {
        var query = _context.Hostels
            .IgnoreQueryFilters()
            .Where(hostel =>
                hostel.TenantId == tenantId &&
                hostel.HostelCode == hostelCode);

        if (excludingHostelId.HasValue)
        {
            query = query.Where(hostel =>
                hostel.HostelId != excludingHostelId.Value);
        }

        return query.AnyAsync();
    }

    public async Task<List<Hostel>> GetAllAsync(long tenantId)
    {
        return await _context.Hostels
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.HostelId)
            .ToListAsync();
    }

    public async Task<Hostel?> GetByIdAsync(
        long hostelId,
        long tenantId)
    {
        return await _context.Hostels
            .FirstOrDefaultAsync(
                x => x.HostelId == hostelId &&
                     x.TenantId == tenantId);
    }

    public Task<Hostel?> GetByIdForUpdateAsync(
        long hostelId,
        long tenantId)
    {
        return _context.Hostels
            .FromSqlInterpolated(
                $"SELECT * FROM \"Hostels\" WHERE \"HostelId\" = {hostelId} AND \"TenantId\" = {tenantId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync();
    }

    public async Task<bool> UpdateAsync(
        Hostel hostel,
        long tenantId)
    {
        try
        {
            var updated = await _context.Hostels
                .Where(x => x.HostelId == hostel.HostelId &&
                            x.TenantId == tenantId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.HostelName, hostel.HostelName)
                    .SetProperty(x => x.HostelCode, hostel.HostelCode)
                    .SetProperty(x => x.Address, hostel.Address)
                    .SetProperty(x => x.TimeZone, hostel.TimeZone));

            return updated > 0;
        }
        catch (PostgresException exception)
            when (IsHostelNameConflict(exception))
        {
            throw DuplicateHostelNameException();
        }
    }

    public async Task<bool> DeactivateAsync(
        long hostelId,
        long tenantId)
    {
        var updated = await _context.Hostels
            .Where(x => x.HostelId == hostelId &&
                        x.TenantId == tenantId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsActive, false));

        return updated > 0;
    }

    public async Task<bool> ReactivateAsync(
        long hostelId,
        long tenantId)
    {
        var updated = await _context.Hostels
            .Where(x => x.HostelId == hostelId &&
                        x.TenantId == tenantId &&
                        !x.IsActive)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsActive, true));

        return updated > 0;
    }

    private static bool IsHostelNameConflict(Exception exception)
    {
        for (Exception? current = exception;
             current is not null;
             current = current.InnerException)
        {
            if (current is PostgresException postgresException &&
                postgresException.SqlState == PostgresErrorCodes.UniqueViolation &&
                postgresException.ConstraintName ==
                "UX_Hostels_TenantId_NormalizedHostelName")
            {
                return true;
            }
        }

        return false;
    }

    private static BusinessRuleException DuplicateHostelNameException() =>
        new("A hostel with this name already exists in the tenant.");
}
