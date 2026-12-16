using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.BalanceTransfer;
using MaaChhatralaya.Application.DTOs.Reports;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class FinancialReportingIntegrationTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Branch_snapshot_counts_current_ownership_once_and_discloses_unattributed_and_legacy()
    {
        await fixture.ResetAndSeedAsync();
        var destination = await AddDestinationAsync();
        await MarkLegacyUnknownAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        await AssignAsync(client, 1000m);
        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, 350m)).StatusCode);
        var studentId = fixture.Data.StudentA.StudentId;
        var source = fixture.Data.StudentA.BranchId;
        var preview = await PreviewAsync(client, source, destination);
        var transfer = await client.PostAsJsonAsync($"/api/students/{studentId}/balance-transfers",
            new BalanceTransferRequest
            {
                SourceBranchId = source,
                DestinationBranchId = destination,
                SnapshotToken = preview.SnapshotToken,
                IdempotencyKey = "report-transfer"
            });
        Assert.Equal(HttpStatusCode.OK, transfer.StatusCode);
        var returnPreview = await PreviewAsync(client, destination, source);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            $"/api/students/{studentId}/balance-transfers",
            new BalanceTransferRequest
            {
                SourceBranchId = destination,
                DestinationBranchId = source,
                SnapshotToken = returnPreview.SnapshotToken,
                IdempotencyKey = "report-return"
            })).StatusCode);
        var secondPreview = await PreviewAsync(client, source, destination);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            $"/api/students/{studentId}/balance-transfers",
            new BalanceTransferRequest
            {
                SourceBranchId = source,
                DestinationBranchId = destination,
                SnapshotToken = secondPreview.SnapshotToken,
                IdempotencyKey = "report-retransfer"
            })).StatusCode);

        await using (var setup = fixture.CreateDbContext())
        {
            var seed = await setup.StudentFeeAssignments.OrderBy(item => item.Id).FirstAsync();
            setup.StudentFeeAssignments.Add(new StudentFeeAssignment
            {
                TenantId = seed.TenantId,
                StudentId = seed.StudentId,
                FeeStructureId = seed.FeeStructureId,
                AssignedAmount = 75m,
                EffectiveFrom = DateTime.UtcNow.AddDays(1),
                DueDate = DateTime.UtcNow.AddDays(30),
                IsActive = true,
                PayableStatus = FeeAssignmentPayableStatus.Payable,
                CreatedByUserId = seed.CreatedByUserId
            });
            await setup.SaveChangesAsync();
        }

        var report = await GetReportAsync(client);
        Assert.Equal(725m, report.TotalOutstandingAmount);
        Assert.Equal(75m, report.UnattributedOutstandingAmount);
        Assert.Equal(1000m, report.UnknownLegacyAmount);
        Assert.Equal(1, report.UnknownAssignmentCount);
        Assert.Equal(100m, report.LegacyPaymentAmount);
        Assert.Equal(0m, report.UnallocatedCredit);
        var branch = Assert.Single(report.Branches);
        Assert.Equal(destination, branch.BranchId);
        Assert.Equal(650m, branch.OutstandingAmount);
        Assert.Equal(report.TotalOutstandingAmount,
            report.Branches.Sum(item => item.OutstandingAmount) + report.UnattributedOutstandingAmount);

        using var otherTenant = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-b"]);
        var foreign = await GetReportAsync(otherTenant);
        Assert.Empty(foreign.Branches);
        Assert.Equal(400m, foreign.UnattributedOutstandingAmount);
        Assert.Equal(900m, foreign.LegacyPaymentAmount);

        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, 1000m)).StatusCode);
        var paid = await GetReportAsync(client);
        Assert.Equal(0m, paid.TotalOutstandingAmount);
        Assert.Empty(paid.Branches);
        Assert.Equal(275m, paid.UnallocatedCredit);
        Assert.Equal(1000m, paid.UnknownLegacyAmount);
        Assert.Equal(100m, paid.LegacyPaymentAmount);

        var collection = await client.GetFromJsonAsync<FeeCollectionReportDto>("/api/Report/fees");
        Assert.NotNull(collection);
        Assert.Equal(1450m, collection.TotalCollected);
        Assert.Equal(100m, collection.LegacyPaymentAmount);
        Assert.Equal(275m, collection.UnallocatedCredit);
        Assert.Equal(1000m, collection.UnknownLegacyAmount);
    }

    [Fact]
    public async Task Snapshot_remains_consistent_if_a_transfer_commits_during_the_report()
    {
        await fixture.ResetAndSeedAsync();
        var destination = await AddDestinationAsync();
        await MarkLegacyUnknownAsync();
        var gate = new OwnershipReadGate();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var configured = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<HostelDbContext>();
                services.RemoveAll<DbContextOptions<HostelDbContext>>();
                services.AddDbContext<HostelDbContext>(options =>
                    options.UseNpgsql(fixture.ConnectionString).AddInterceptors(gate));
            }));
        using var client = configured.CreateClient();
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(configured.Services, fixture.Data.Users["admin-a"]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        await AssignAsync(client, 300m);
        var source = fixture.Data.StudentA.BranchId;
        var preview = await PreviewAsync(client, source, destination);
        gate.Arm();
        var pendingReport = GetReportAsync(client);
        try
        {
            await gate.WaitAsync();
            var response = await client.PostAsJsonAsync(
                $"/api/students/{fixture.Data.StudentA.StudentId}/balance-transfers",
                new BalanceTransferRequest
                {
                    SourceBranchId = source,
                    DestinationBranchId = destination,
                    SnapshotToken = preview.SnapshotToken,
                    IdempotencyKey = "report-concurrency"
                });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            gate.Release();
            var before = await pendingReport;
            Assert.Equal(source, Assert.Single(before.Branches).BranchId);
            var after = await GetReportAsync(client);
            Assert.Equal(destination, Assert.Single(after.Branches).BranchId);
            Assert.Equal(300m, before.TotalOutstandingAmount);
            Assert.Equal(before.TotalOutstandingAmount, after.TotalOutstandingAmount);
        }
        finally
        {
            gate.Release();
        }
    }

    [Fact]
    public async Task Reporting_permission_is_delegable_revocable_and_separate_from_transfer()
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var accountant = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["accountant-a"]);
        Assert.Equal(HttpStatusCode.Forbidden, (await accountant.GetAsync("/api/Report/branch-outstanding")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await accountant.GetAsync($"/api/Finance/student/{fixture.Data.StudentA.StudentId}")).StatusCode);
        var roleId = fixture.Data.Users["accountant-a"].RoleId;
        User otherAccountant;
        await using (var setup = fixture.CreateDbContext())
        {
            setup.RolePermissionGrants.Add(new RolePermissionGrant
            {
                TenantId = fixture.Data.TenantA.TenantId,
                RoleId = roleId,
                PermissionCode = PermissionCodes.ReadFinancialReports
            });
            otherAccountant = new User
            {
                TenantId = fixture.Data.TenantB.TenantId,
                RoleId = roleId,
                Username = "report-accountant-b",
                FullName = "Report Accountant B",
                PasswordHash = fixture.Data.Users["accountant-a"].PasswordHash,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            setup.Users.Add(otherAccountant);
            await setup.SaveChangesAsync();
            otherAccountant.Role = await setup.SystemRoles.SingleAsync(role => role.RoleId == roleId);
        }
        using var tenantB = await factory.CreateAuthenticatedClientAsync(otherAccountant);
        Assert.Equal(HttpStatusCode.Forbidden, (await tenantB.GetAsync("/api/Report/branch-outstanding")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await accountant.GetAsync("/api/Report/branch-outstanding")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await accountant.GetAsync("/api/Report/fees")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await accountant.GetAsync("/api/Dashboard/summary")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await accountant.GetAsync($"/api/Finance/student/{fixture.Data.StudentA.StudentId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await accountant.GetAsync("/api/Report/students")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await accountant.GetAsync($"/api/students/{fixture.Data.StudentA.StudentId}/balance-transfers/preview?sourceBranchId=1&destinationBranchId=2")).StatusCode);
        await using (var revoke = fixture.CreateDbContext())
        {
            revoke.RolePermissionGrants.Remove(await revoke.RolePermissionGrants.SingleAsync(item =>
                item.RoleId == roleId && item.TenantId == fixture.Data.TenantA.TenantId &&
                item.PermissionCode == PermissionCodes.ReadFinancialReports));
            await revoke.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await accountant.GetAsync("/api/Report/branch-outstanding")).StatusCode);
    }

    private async Task<long> AddDestinationAsync()
    {
        await using var context = fixture.CreateDbContext();
        var branch = new Branch
        {
            TenantId = fixture.Data.TenantA.TenantId,
            BranchCode = "REPORT-DEST",
            BranchName = "Report Destination",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        return branch.BranchId;
    }

    private async Task MarkLegacyUnknownAsync()
    {
        await using var context = fixture.CreateDbContext();
        var assignment = await context.StudentFeeAssignments.SingleAsync();
        assignment.PayableStatus = FeeAssignmentPayableStatus.Unknown;
        await context.SaveChangesAsync();
    }

    private async Task AssignAsync(HttpClient client, decimal amount)
    {
        var result = await client.PostAsJsonAsync("/api/FeeAssignment", new
        {
            StudentId = fixture.Data.StudentA.StudentId,
            FeeStructureId = fixture.Data.FeeStructureA.Id,
            BranchId = fixture.Data.StudentA.BranchId,
            AssignedAmount = amount,
            DueDate = DateTime.UtcNow.AddDays(30)
        });
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
    }

    private Task<HttpResponseMessage> PayAsync(HttpClient client, decimal amount) =>
        client.PostAsJsonAsync("/api/FeeCollection/pay", new
        {
            StudentId = fixture.Data.StudentA.StudentId,
            Amount = amount,
            PaymentMode = "Cash",
            Remarks = "Reporting test"
        });

    private async Task<BalanceTransferPreview> PreviewAsync(HttpClient client, long source, long destination)
    {
        var response = await client.GetFromJsonAsync<ApiResponse<BalanceTransferPreview>>(
            $"/api/students/{fixture.Data.StudentA.StudentId}/balance-transfers/preview?sourceBranchId={source}&destinationBranchId={destination}");
        Assert.NotNull(response?.Data);
        return response.Data;
    }

    private static async Task<BranchOutstandingReportDto> GetReportAsync(HttpClient client)
    {
        var response = await client.GetFromJsonAsync<BranchOutstandingReportDto>("/api/Report/branch-outstanding");
        Assert.NotNull(response);
        return response;
    }

    private sealed class OwnershipReadGate : DbCommandInterceptor
    {
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _armed;
        public void Arm() => Interlocked.Exchange(ref _armed, 1);
        public Task WaitAsync() => _reached.Task.WaitAsync(TimeSpan.FromSeconds(15));
        public void Release() => _release.TrySetResult();

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("\"AssignmentOwnerships\"", StringComparison.Ordinal) &&
                Interlocked.CompareExchange(ref _armed, 0, 1) == 1)
            {
                _reached.TrySetResult();
                await _release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            }
            return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
