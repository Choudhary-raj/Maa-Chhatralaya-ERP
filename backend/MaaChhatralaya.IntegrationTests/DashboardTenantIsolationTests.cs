using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class DashboardTenantIsolationTests
{
    private readonly PostgresFixture _fixture;

    public DashboardTenantIsolationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Summary_and_outstanding_fees_are_scoped_to_authenticated_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var tenantAClient =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);
        using var tenantBClient =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-b"]);

        var summaryA =
            await tenantAClient.GetAsync("/api/Dashboard/summary");
        var outstandingA =
            await tenantAClient.GetAsync(
                "/api/Dashboard/outstanding-fees");
        var summaryB =
            await tenantBClient.GetAsync("/api/Dashboard/summary");

        Assert.Equal(HttpStatusCode.OK, summaryA.StatusCode);
        Assert.Equal(HttpStatusCode.OK, outstandingA.StatusCode);
        Assert.Equal(HttpStatusCode.OK, summaryB.StatusCode);

        using var summaryJson =
            JsonDocument.Parse(await summaryA.Content.ReadAsStringAsync());
        var summary = summaryJson.RootElement.GetProperty("data");
        Assert.Equal(1, summary.GetProperty("totalStudents").GetInt32());
        Assert.Equal(2, summary.GetProperty("totalBeds").GetInt32());
        Assert.Equal(1, summary.GetProperty("occupiedBeds").GetInt32());
        Assert.Equal(1, summary.GetProperty("vacantBeds").GetInt32());
        Assert.Equal(100m, summary.GetProperty("totalCollection").GetDecimal());
        Assert.Equal(1, summary.GetProperty("totalComplaints").GetInt32());
        Assert.Equal(1, summary.GetProperty("openComplaints").GetInt32());
        Assert.Equal(
            1,
            summary.GetProperty("visitorsInsideCampus").GetInt32());

        using var outstandingJson =
            JsonDocument.Parse(
                await outstandingA.Content.ReadAsStringAsync());
        Assert.Equal(
            1000m,
            outstandingJson.RootElement
                .GetProperty("totalAssignedAmount").GetDecimal());
        Assert.Equal(
            100m,
            outstandingJson.RootElement
                .GetProperty("totalCollectedAmount").GetDecimal());
        Assert.Equal(
            1000m,
            outstandingJson.RootElement
                .GetProperty("totalOutstandingAmount").GetDecimal());
        Assert.Equal(100m, outstandingJson.RootElement.GetProperty("legacyPaymentAmount").GetDecimal());
        Assert.Equal(0m, outstandingJson.RootElement.GetProperty("unallocatedCredit").GetDecimal());
        Assert.Equal(
            1,
            outstandingJson.RootElement
                .GetProperty("totalDefaulters").GetInt32());

        using var summaryBJson =
            JsonDocument.Parse(await summaryB.Content.ReadAsStringAsync());
        var summaryBData = summaryBJson.RootElement.GetProperty("data");
        Assert.Equal(1, summaryBData.GetProperty("totalStudents").GetInt32());
        Assert.Equal(1, summaryBData.GetProperty("totalBeds").GetInt32());
        Assert.Equal(900m, summaryBData.GetProperty("totalCollection").GetDecimal());
    }
}
