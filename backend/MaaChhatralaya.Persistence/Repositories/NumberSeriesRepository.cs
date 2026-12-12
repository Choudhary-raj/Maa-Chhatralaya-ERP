using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class NumberSeriesRepository : INumberSeriesRepository
{
    private readonly HostelDbContext _context;
    private readonly ITenantExecutionContext _tenantContext;

    public NumberSeriesRepository(HostelDbContext context, ITenantExecutionContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<NumberSeries?> GetSeriesAsync(IdentifierType identifierType)
    {
        var tenantId = ValidateContext(identifierType);
        return await _context.NumberSeries
            .FromSqlInterpolated(
                $"SELECT * FROM number_series WHERE \"TenantId\" = {tenantId} AND \"IdentifierType\" = {(int)identifierType} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync();
    }

    public async Task CreateSeriesAsync(IdentifierType identifierType, string prefix)
    {
        var tenantId = ValidateContext(identifierType);
        if (!NumberSeries.IsValidPrefix(prefix))
        {
            throw new ArgumentException(
                "Prefix must contain 1 to 20 uppercase ASCII letters or digits, with hyphens only between nonempty segments.",
                nameof(prefix));
        }

        _context.NumberSeries.Add(new NumberSeries
        {
            TenantId = tenantId,
            IdentifierType = identifierType,
            Prefix = prefix,
            LastNumber = 0
        });
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateSeriesAsync(IdentifierType identifierType, long expectedLastNumber)
    {
        var tenantId = ValidateContext(identifierType);
        if (expectedLastNumber < 0 || expectedLastNumber == long.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(expectedLastNumber));
        }

        var updated = await _context.NumberSeries
            .Where(series => series.TenantId == tenantId &&
                             series.IdentifierType == identifierType &&
                             series.LastNumber == expectedLastNumber)
            .ExecuteUpdateAsync(setters => setters.SetProperty(
                series => series.LastNumber, expectedLastNumber + 1));
        return updated == 1;
    }

    public async Task<bool> UpdatePrefixAsync(
        IdentifierType identifierType,
        string prefix,
        long expectedConfigurationVersion)
    {
        var tenantId = ValidateContext(identifierType);
        if (!NumberSeries.IsValidPrefix(prefix))
        {
            throw new ArgumentException("Invalid number series prefix.", nameof(prefix));
        }

        if (expectedConfigurationVersion <= 0 || expectedConfigurationVersion == long.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(expectedConfigurationVersion));
        }

        var updated = await _context.NumberSeries
            .Where(series => series.TenantId == tenantId &&
                             series.IdentifierType == identifierType &&
                             series.ConfigurationVersion == expectedConfigurationVersion)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(series => series.Prefix, prefix)
                .SetProperty(series => series.ConfigurationVersion, expectedConfigurationVersion + 1));
        return updated == 1;
    }

    private long ValidateContext(IdentifierType identifierType)
    {
        if (_tenantContext.TenantId <= 0 ||
            _tenantContext.TenantId != _context.CurrentTenantId)
        {
            throw new InvalidOperationException("A matching tenant context is required for number series.");
        }

        if (!Enum.IsDefined(identifierType))
        {
            throw new ArgumentOutOfRangeException(nameof(identifierType));
        }

        if (_context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Number series operations require an active transaction.");
        }

        return _tenantContext.TenantId;
    }
}
