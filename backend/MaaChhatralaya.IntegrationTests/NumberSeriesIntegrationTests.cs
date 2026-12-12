using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Services;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class NumberSeriesIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public NumberSeriesIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Counters_are_isolated_by_tenant_and_type_and_duplicate_series_are_rejected()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantA = _fixture.Data.TenantA.TenantId;
        var tenantB = _fixture.Data.TenantB.TenantId;
        await CreateSeries(tenantA, IdentifierType.Student, "MCH-2026");
        await CreateSeries(tenantA, IdentifierType.Employee, "MCH-2026");
        await CreateSeries(tenantB, IdentifierType.Student, "MCH");

        Assert.Equal("MCH-2026-STU-000001", await Generate(tenantA, IdentifierType.Student));
        Assert.Equal("MCH-2026-EMP-000001", await Generate(tenantA, IdentifierType.Employee));
        Assert.Equal("MCH-STU-000001", await Generate(tenantB, IdentifierType.Student));
        Assert.Equal("MCH-2026-STU-000002", await Generate(tenantA, IdentifierType.Student));

        var error = await Assert.ThrowsAsync<DbUpdateException>(
            () => CreateSeries(tenantA, IdentifierType.Student, "OTHER"));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(error.InnerException).SqlState);

        await using var context = _fixture.CreateDbContextForTenant(tenantA);
        Assert.Equal(2, await context.NumberSeries.CountAsync());
        Assert.All(await context.NumberSeries.ToListAsync(),
            series => Assert.Equal(tenantA, series.TenantId));
    }

    [Fact]
    public async Task Parallel_transactions_issue_distinct_numbers_and_rollback_does_not_advance_counter()
    {
        await _fixture.ResetAndSeedAsync();
        var tenant = _fixture.Data.TenantA.TenantId;
        await CreateSeries(tenant, IdentifierType.Student, "MCH");

        var values = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => Generate(tenant, IdentifierType.Student)));
        Assert.Equal(20, values.Distinct().Count());
        Assert.Contains("MCH-STU-000001", values);
        Assert.Contains("MCH-STU-000020", values);

        await using (var context = _fixture.CreateDbContextForTenant(tenant))
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            var generator = new BusinessIdentifierGenerator(
                new NumberSeriesRepository(context, new TenantContext(tenant)));
            Assert.Equal("MCH-STU-000021", await generator.GenerateAsync(IdentifierType.Student));
            await transaction.RollbackAsync();
        }

        Assert.Equal("MCH-STU-000021", await Generate(tenant, IdentifierType.Student));
    }

    [Fact]
    public async Task Repository_requires_valid_tenant_transaction_and_prefix()
    {
        await _fixture.ResetAndSeedAsync();
        var tenant = _fixture.Data.TenantA.TenantId;
        await using var context = _fixture.CreateDbContextForTenant(tenant);
        var repository = new NumberSeriesRepository(context, new TenantContext(tenant));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.GetSeriesAsync(IdentifierType.Student));

        await using var transaction = await context.Database.BeginTransactionAsync();
        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.CreateSeriesAsync(IdentifierType.Student, "MCH--STU"));
        var foreignContext = new NumberSeriesRepository(context, new TenantContext(_fixture.Data.TenantB.TenantId));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => foreignContext.GetSeriesAsync(IdentifierType.Student));
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task Database_prefix_constraint_enforces_segments_and_maximum_length()
    {
        await _fixture.ResetAndSeedAsync();
        var tenant = _fixture.Data.TenantA.TenantId;
        var prefixes = new (string Prefix, bool Valid)[]
        {
            ("MCH", true),
            ("MCH-2026", true),
            ("BOYS-HOSTEL", true),
            ("GIRLS-WING", true),
            ("AUR", true),
            ("A-B-C", true),
            ("12345678901234567890", true),
            ("-", false),
            ("--", false),
            ("MCH--", false),
            ("--HOSTEL", false),
            ("MCH_", false),
            ("MCH SPACE", false),
            ("MCH--HOSTEL", false),
            ("MCH\n", false),
            ("123456789012345678901", false)
        };

        foreach (var (prefix, valid) in prefixes)
        {
            await using var context = _fixture.CreateDbContextForTenant(tenant);
            await using var transaction = await context.Database.BeginTransactionAsync();
            context.NumberSeries.Add(new NumberSeries
            {
                TenantId = tenant,
                IdentifierType = IdentifierType.Student,
                Prefix = prefix
            });

            if (valid)
            {
                await context.SaveChangesAsync();
            }
            else
            {
                var exception = await Assert.ThrowsAsync<DbUpdateException>(
                    () => context.SaveChangesAsync());
                var sqlState = Assert.IsType<PostgresException>(exception.InnerException).SqlState;
                Assert.Contains(sqlState, new[]
                {
                    PostgresErrorCodes.CheckViolation,
                    PostgresErrorCodes.StringDataRightTruncation
                });
            }

            await transaction.RollbackAsync();
        }
    }

    [Fact]
    public async Task Runtime_database_role_can_create_and_increment_a_series()
    {
        await _fixture.ResetAndSeedAsync();
        var tenant = _fixture.Data.TenantA.TenantId;
        await using var context = _fixture.CreateDbContextForTenant(
            tenant, _fixture.RuntimeConnectionString);
        await using var transaction = await context.Database.BeginTransactionAsync();
        var repository = new NumberSeriesRepository(context, new TenantContext(tenant));
        await repository.CreateSeriesAsync(IdentifierType.Student, "MCH");
        var generator = new BusinessIdentifierGenerator(repository);
        Assert.Equal("MCH-STU-000001", await generator.GenerateAsync(IdentifierType.Student));
        await transaction.CommitAsync();
    }

    private async Task CreateSeries(long tenantId, IdentifierType type, string prefix)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        await using var transaction = await context.Database.BeginTransactionAsync();
        var repository = new NumberSeriesRepository(context, new TenantContext(tenantId));
        await repository.CreateSeriesAsync(type, prefix);
        await transaction.CommitAsync();
    }

    private async Task<string> Generate(long tenantId, IdentifierType type)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        await using var transaction = await context.Database.BeginTransactionAsync();
        var generator = new BusinessIdentifierGenerator(
            new NumberSeriesRepository(context, new TenantContext(tenantId)));
        var identifier = await generator.GenerateAsync(type);
        await transaction.CommitAsync();
        return identifier;
    }

    private sealed class TenantContext(long tenantId) : ITenantExecutionContext
    {
        public long TenantId => tenantId;
    }
}
