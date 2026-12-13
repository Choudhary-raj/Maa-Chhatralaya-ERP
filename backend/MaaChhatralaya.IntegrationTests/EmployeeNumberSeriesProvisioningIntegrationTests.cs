using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.NumberSeries;
using MaaChhatralaya.Application.Services;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Persistence;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class EmployeeNumberSeriesProvisioningIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public EmployeeNumberSeriesProvisioningIntegrationTests(
        PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Provisioning_uses_each_tenant_student_prefix_and_is_idempotent()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantAId = _fixture.Data.TenantA.TenantId;
        var tenantBId = _fixture.Data.TenantB.TenantId;
        await AddSeriesAsync(tenantAId, IdentifierType.Student, "MCH");
        await AddSeriesAsync(tenantBId, IdentifierType.Student, "OTHER");

        var tenantAResult = await ProvisionAsync(tenantAId);
        var tenantBResult = await ProvisionAsync(tenantBId);
        var repeatedTenantAResult = await ProvisionAsync(tenantAId);

        Assert.Equal(
            EmployeeNumberSeriesProvisioningStatus.Created,
            tenantAResult.Status);
        Assert.Equal("MCH", tenantAResult.Prefix);
        Assert.Equal(0, tenantAResult.LastNumber);
        Assert.Equal(
            EmployeeNumberSeriesProvisioningStatus.Created,
            tenantBResult.Status);
        Assert.Equal("OTHER", tenantBResult.Prefix);
        Assert.Equal(0, tenantBResult.LastNumber);
        Assert.Equal(
            EmployeeNumberSeriesProvisioningStatus.AlreadyExists,
            repeatedTenantAResult.Status);

        await using var verifyTenantA =
            _fixture.CreateDbContextForTenant(tenantAId);
        await using var verifyTenantB =
            _fixture.CreateDbContextForTenant(tenantBId);

        var seriesA = await verifyTenantA.NumberSeries.SingleAsync(
            series => series.IdentifierType == IdentifierType.Employee);
        var seriesB = await verifyTenantB.NumberSeries.SingleAsync(
            series => series.IdentifierType == IdentifierType.Employee);
        Assert.Equal("MCH", seriesA.Prefix);
        Assert.Equal("OTHER", seriesB.Prefix);
        Assert.Equal(0, seriesA.LastNumber);
        Assert.Equal(0, seriesB.LastNumber);
    }

    [Fact]
    public async Task Provisioning_preserves_existing_series_and_reports_missing_student_series()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantAId = _fixture.Data.TenantA.TenantId;
        var tenantBId = _fixture.Data.TenantB.TenantId;
        await AddSeriesAsync(tenantAId, IdentifierType.Student, "MCH");
        await AddSeriesAsync(tenantAId, IdentifierType.Employee, "KEEP", 17);

        var existingResult = await ProvisionAsync(tenantAId);
        var missingStudentResult = await ProvisionAsync(tenantBId);

        Assert.Equal(
            EmployeeNumberSeriesProvisioningStatus.AlreadyExists,
            existingResult.Status);
        Assert.Equal("KEEP", existingResult.Prefix);
        Assert.Equal(17, existingResult.LastNumber);
        Assert.Equal(
            EmployeeNumberSeriesProvisioningStatus.StudentSeriesMissing,
            missingStudentResult.Status);

        await using var verifyTenantA =
            _fixture.CreateDbContextForTenant(tenantAId);
        await using var verifyTenantB =
            _fixture.CreateDbContextForTenant(tenantBId);

        var existingSeries = await verifyTenantA.NumberSeries.SingleAsync(
            series => series.IdentifierType == IdentifierType.Employee);
        Assert.Equal("KEEP", existingSeries.Prefix);
        Assert.Equal(17, existingSeries.LastNumber);
        Assert.False(await verifyTenantB.NumberSeries.AnyAsync(
            series => series.IdentifierType == IdentifierType.Employee));
    }

    private async Task<EmployeeNumberSeriesProvisioningResult> ProvisionAsync(
        long tenantId)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var tenantContext = new TestTenantExecutionContext();
        var service = new EmployeeNumberSeriesProvisioningService(
            new NumberSeriesRepository(context, tenantContext),
            new TenantRepository(context),
            tenantContext,
            new UnitOfWork(context, tenantContext));

        return await service.ProvisionAsync(tenantId);
    }

    private async Task AddSeriesAsync(
        long tenantId,
        IdentifierType identifierType,
        string prefix,
        long lastNumber = 0)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        context.NumberSeries.Add(new NumberSeries
        {
            TenantId = tenantId,
            IdentifierType = identifierType,
            Prefix = prefix,
            LastNumber = lastNumber
        });
        await context.SaveChangesAsync();
    }

    private sealed class TestTenantExecutionContext
        : IBackgroundTenantExecutionContext
    {
        public long TenantId { get; private set; }

        public void SetTenantId(long tenantId)
        {
            TenantId = tenantId;
        }
    }
}
