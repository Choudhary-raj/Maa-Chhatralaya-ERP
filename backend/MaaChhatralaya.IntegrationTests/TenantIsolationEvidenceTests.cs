using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.Application.DTOs.Recovery;
using MaaChhatralaya.Application.DTOs.Reports;
using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class TenantIsolationEvidenceTests
{
    private readonly PostgresFixture _fixture;

    public TenantIsolationEvidenceTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Student_and_fee_reports_return_only_the_callers_tenant_data()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var tenantA = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        using var tenantB = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-b"]);

        var studentsA = await tenantA.GetFromJsonAsync<List<StudentReportDto>>(
            "/api/Report/students");
        var studentsB = await tenantB.GetFromJsonAsync<List<StudentReportDto>>(
            "/api/Report/students");
        var feesA = await tenantA.GetFromJsonAsync<FeeCollectionReportDto>(
            "/api/Report/fees");
        var feesB = await tenantB.GetFromJsonAsync<FeeCollectionReportDto>(
            "/api/Report/fees");

        Assert.Equal(_fixture.Data.StudentA.StudentId, Assert.Single(studentsA!).StudentId);
        Assert.Equal(_fixture.Data.StudentB.StudentId, Assert.Single(studentsB!).StudentId);
        Assert.NotNull(feesA);
        Assert.NotNull(feesB);
        Assert.Equal(100m, feesA.TotalCollected);
        Assert.Equal(900m, feesB.TotalCollected);
    }

    [Fact]
    public async Task Recovery_cases_are_tenant_scoped_for_listing_and_status_changes()
    {
        await _fixture.ResetAndSeedAsync();
        long caseAId;
        long caseBId;
        await using (var context = _fixture.CreateDbContext())
        {
            var caseA = new RecoveryCase
            {
                TenantId = _fixture.Data.TenantA.TenantId,
                StudentId = _fixture.Data.StudentA.StudentId,
                CreatedByUserId = _fixture.Data.Users["superadmin-a"].UserId,
                PendingAmount = 100m,
                CreatedAt = DateTime.UtcNow
            };
            var caseB = new RecoveryCase
            {
                TenantId = _fixture.Data.TenantB.TenantId,
                StudentId = _fixture.Data.StudentB.StudentId,
                CreatedByUserId = _fixture.Data.Users["superadmin-b"].UserId,
                PendingAmount = 200m,
                CreatedAt = DateTime.UtcNow
            };
            context.RecoveryCases.AddRange(caseA, caseB);
            await context.SaveChangesAsync();
            caseAId = caseA.Id;
            caseBId = caseB.Id;
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var tenantA = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        using var tenantB = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-b"]);

        var casesA = await tenantA.GetFromJsonAsync<List<RecoveryCase>>("/api/RecoveryCase");
        var casesB = await tenantB.GetFromJsonAsync<List<RecoveryCase>>("/api/RecoveryCase");
        Assert.Equal(caseAId, Assert.Single(casesA!).Id);
        Assert.Equal(caseBId, Assert.Single(casesB!).Id);

        var update = new UpdateRecoveryStatusRequest { Status = "Contacted" };
        var foreignResponse = await tenantA.PutAsJsonAsync(
            $"/api/RecoveryCase/{caseBId}/status", update);
        Assert.False(foreignResponse.IsSuccessStatusCode);
        var ownResponse = await tenantA.PutAsJsonAsync(
            $"/api/RecoveryCase/{caseAId}/status", update);
        Assert.Equal(HttpStatusCode.OK, ownResponse.StatusCode);

        await using var verify = _fixture.CreateDbContext();
        Assert.Equal("Contacted", (await verify.RecoveryCases.SingleAsync(x => x.Id == caseAId)).Status);
        Assert.Equal("Pending", (await verify.RecoveryCases
            .IgnoreQueryFilters()
            .SingleAsync(x => x.Id == caseBId)).Status);
    }
}
