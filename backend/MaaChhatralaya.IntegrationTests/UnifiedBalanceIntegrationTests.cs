using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class UnifiedBalanceIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public UnifiedBalanceIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Ledger_dashboard_and_report_share_allocated_balance_and_separate_legacy_and_credit()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var setup = _fixture.CreateDbContext())
        {
            var first = await setup.StudentFeeAssignments.SingleAsync();
            first.IsActive = false;
            setup.StudentFeeAssignments.AddRange(
                CreateAssignment(first, 500m, FeeAssignmentPayableStatus.Payable),
                CreateAssignment(first, 250m, FeeAssignmentPayableStatus.Unknown),
                CreateAssignment(first, 300m, FeeAssignmentPayableStatus.Waived),
                CreateAssignment(first, 400m, FeeAssignmentPayableStatus.Cancelled),
                CreateAssignment(first, 500m, FeeAssignmentPayableStatus.WrittenOff));
            await setup.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-a"]);
        var studentId = _fixture.Data.StudentA.StudentId;
        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, studentId, 300m)).StatusCode);
        using (var partialDashboard = await GetJsonAsync(client, "/api/Dashboard/outstanding-fees"))
        {
            Assert.Equal(1, partialDashboard.RootElement.GetProperty("totalDefaulters").GetInt32());
            AssertBalance(partialDashboard.RootElement, "totalOutstandingAmount", 1200m, 300m, 250m, 0m, 100m);
        }
        using (var partialReport = await GetJsonAsync(client, "/api/Report/defaulters"))
        {
            var partialRow = Assert.Single(partialReport.RootElement.EnumerateArray());
            AssertBalance(partialRow, "pendingAmount", 1200m, 300m, 250m, 0m, 100m);
        }
        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, studentId, 900m)).StatusCode);

        using var ledger = await GetJsonAsync(client, $"/api/Finance/student/{studentId}");
        var studentBalance = ledger.RootElement.GetProperty("data");
        Assert.Equal(1500m, studentBalance.GetProperty("totalFee").GetDecimal());
        Assert.Equal(1300m, studentBalance.GetProperty("paidAmount").GetDecimal());
        AssertBalance(studentBalance, "pendingAmount", 300m, 1200m, 250m, 0m, 100m);

        using var dashboard = await GetJsonAsync(client, "/api/Dashboard/outstanding-fees");
        Assert.Equal(1500m, dashboard.RootElement.GetProperty("totalAssignedAmount").GetDecimal());
        Assert.Equal(1300m, dashboard.RootElement.GetProperty("totalCollectedAmount").GetDecimal());
        Assert.Equal(80m, dashboard.RootElement.GetProperty("recoveryPercentage").GetDecimal());
        Assert.Equal(1, dashboard.RootElement.GetProperty("totalDefaulters").GetInt32());
        AssertBalance(dashboard.RootElement, "totalOutstandingAmount", 300m, 1200m, 250m, 0m, 100m);

        using var report = await GetJsonAsync(client, "/api/Report/defaulters");
        var row = Assert.Single(report.RootElement.EnumerateArray());
        Assert.Equal(studentId, row.GetProperty("studentId").GetInt64());
        AssertBalance(row, "pendingAmount", 300m, 1200m, 250m, 0m, 100m);

        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, studentId, 500m)).StatusCode);
        using var after = await GetJsonAsync(client, $"/api/Finance/student/{studentId}");
        AssertBalance(after.RootElement.GetProperty("data"), "pendingAmount", 0m, 1500m, 250m, 200m, 100m);
        using var noDefaulters = await GetJsonAsync(client, "/api/Report/defaulters");
        Assert.Empty(noDefaulters.RootElement.EnumerateArray());
    }

    [Fact]
    public async Task Unknown_only_balances_and_legacy_payments_are_tenant_scoped()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var setup = _fixture.CreateDbContextForTenant(_fixture.Data.TenantB.TenantId))
        {
            var assignment = await setup.StudentFeeAssignments.SingleAsync();
            assignment.PayableStatus = FeeAssignmentPayableStatus.Unknown;
            await setup.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var tenantA = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-a"]);
        using var tenantB = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-b"]);
        var studentB = _fixture.Data.StudentB.StudentId;
        Assert.Equal(HttpStatusCode.NotFound,
            (await tenantA.GetAsync($"/api/Finance/student/{studentB}")).StatusCode);

        using var dashboardA = await GetJsonAsync(tenantA, "/api/Dashboard/outstanding-fees");
        AssertBalance(dashboardA.RootElement, "totalOutstandingAmount", 1000m, 0m, 0m, 0m, 100m, 0);
        using var ledgerB = await GetJsonAsync(tenantB, $"/api/Finance/student/{studentB}");
        AssertBalance(ledgerB.RootElement.GetProperty("data"), "pendingAmount", 0m, 0m, 400m, 0m, 900m);
        using var dashboardB = await GetJsonAsync(tenantB, "/api/Dashboard/outstanding-fees");
        AssertBalance(dashboardB.RootElement, "totalOutstandingAmount", 0m, 0m, 400m, 0m, 900m);
        Assert.Equal(0, dashboardB.RootElement.GetProperty("totalDefaulters").GetInt32());
        using var reportB = await GetJsonAsync(tenantB, "/api/Report/defaulters");
        Assert.Empty(reportB.RootElement.EnumerateArray());
    }

    [Fact]
    public async Task Overallocated_assignment_is_rejected_by_all_balance_consumers()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var setup = _fixture.CreateDbContext())
        {
            var assignment = await setup.StudentFeeAssignments.SingleAsync();
            var payment = new FeeTransaction
            {
                TenantId = assignment.TenantId,
                StudentId = assignment.StudentId,
                Amount = 1100m,
                AllocationVersion = 1,
                PaymentDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                PaymentMode = "Cash"
            };
            setup.FeeTransactions.Add(payment);
            await setup.SaveChangesAsync();
            setup.PaymentAllocations.Add(new PaymentAllocation
            {
                TenantId = assignment.TenantId,
                FeeTransactionId = payment.Id,
                StudentFeeAssignmentId = assignment.Id,
                AllocatedAmount = 1100m,
                CreatedAt = DateTime.UtcNow
            });
            await setup.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-a"]);
        Assert.Equal(HttpStatusCode.Conflict,
            (await client.GetAsync($"/api/Finance/student/{_fixture.Data.StudentA.StudentId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await client.GetAsync("/api/Dashboard/outstanding-fees")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await client.GetAsync("/api/Report/defaulters")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await PayAsync(client, _fixture.Data.StudentA.StudentId, 10m)).StatusCode);
    }

    [Fact]
    public async Task Overallocated_payment_is_rejected_even_when_assignment_has_capacity()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var setup = _fixture.CreateDbContext())
        {
            var assignment = await setup.StudentFeeAssignments.SingleAsync();
            var payment = new FeeTransaction
            {
                TenantId = assignment.TenantId,
                StudentId = assignment.StudentId,
                Amount = 100m,
                AllocationVersion = 1,
                PaymentDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                PaymentMode = "Cash"
            };
            setup.FeeTransactions.Add(payment);
            await setup.SaveChangesAsync();
            setup.PaymentAllocations.Add(new PaymentAllocation
            {
                TenantId = assignment.TenantId,
                FeeTransactionId = payment.Id,
                StudentFeeAssignmentId = assignment.Id,
                AllocatedAmount = 200m,
                CreatedAt = DateTime.UtcNow
            });
            await setup.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-a"]);
        Assert.Equal(HttpStatusCode.Conflict,
            (await client.GetAsync($"/api/Finance/student/{_fixture.Data.StudentA.StudentId}")).StatusCode);
    }

    [Fact]
    public async Task Foreign_payment_allocation_is_rejected_without_using_foreign_payment()
    {
        await _fixture.ResetAndSeedAsync();
        long foreignPaymentId;
        await using (var foreign = _fixture.CreateDbContextForTenant(_fixture.Data.TenantB.TenantId))
        {
            foreignPaymentId = (await foreign.FeeTransactions.SingleAsync()).Id;
        }
        await using (var setup = _fixture.CreateDbContext())
        {
            var assignment = await setup.StudentFeeAssignments.SingleAsync();
            setup.PaymentAllocations.Add(new PaymentAllocation
            {
                TenantId = assignment.TenantId,
                FeeTransactionId = foreignPaymentId,
                StudentFeeAssignmentId = assignment.Id,
                AllocatedAmount = 10m,
                CreatedAt = DateTime.UtcNow
            });
            await setup.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-a"]);
        Assert.Equal(HttpStatusCode.Conflict,
            (await client.GetAsync($"/api/Finance/student/{_fixture.Data.StudentA.StudentId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await client.GetAsync("/api/Dashboard/outstanding-fees")).StatusCode);
    }

    private static StudentFeeAssignment CreateAssignment(
        StudentFeeAssignment first, decimal amount, FeeAssignmentPayableStatus status) => new()
    {
        TenantId = first.TenantId,
        StudentId = first.StudentId,
        FeeStructureId = first.FeeStructureId,
        AssignedAmount = amount,
        EffectiveFrom = first.EffectiveFrom.AddDays(1),
        DueDate = first.DueDate,
        IsActive = true,
        PayableStatus = status,
        CreatedByUserId = first.CreatedByUserId
    };

    private static Task<HttpResponseMessage> PayAsync(HttpClient client, long studentId, decimal amount) =>
        client.PostAsJsonAsync("/api/FeeCollection/pay", new
        {
            StudentId = studentId,
            Amount = amount,
            PaymentMode = "Cash",
            Remarks = "Unified balance test"
        });

    private static async Task<JsonDocument> GetJsonAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static void AssertBalance(
        JsonElement element, string outstandingName, decimal outstanding, decimal allocated,
        decimal unknown, decimal credit, decimal legacy, int unknownCount = 1)
    {
        Assert.Equal(outstanding, element.GetProperty(outstandingName).GetDecimal());
        Assert.Equal(allocated, element.GetProperty("allocatedAmount").GetDecimal());
        Assert.Equal(unknown, element.GetProperty("unknownLegacyAmount").GetDecimal());
        Assert.Equal(unknownCount, element.GetProperty("unknownAssignmentCount").GetInt32());
        Assert.Equal(credit, element.GetProperty("unallocatedCredit").GetDecimal());
        Assert.Equal(legacy, element.GetProperty("legacyPaymentAmount").GetDecimal());
    }
}
