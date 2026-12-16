using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.BalanceTransfer;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class BalanceTransferIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public BalanceTransferIntegrationTests(PostgresFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Full_transfer_is_idempotent_preserves_assignments_and_supports_a_later_transfer()
    {
        await _fixture.ResetAndSeedAsync();
        var destination = await AddBranchAsync("DEST");
        await MarkLegacyUnknownAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        await AssignAsync(client, _fixture.Data.StudentA.BranchId, 1000m);
        await AssignAsync(client, _fixture.Data.StudentA.BranchId, 300m);
        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, 350m)).StatusCode);
        await using var before = _fixture.CreateDbContext();
        var originals = await before.StudentFeeAssignments.AsNoTracking().OrderBy(item => item.Id).ToListAsync();
        var originalOwnership = await before.AssignmentOwnerships.AsNoTracking().OrderBy(item => item.Id).ToListAsync();
        var allocationsBefore = await before.PaymentAllocations.AsNoTracking().OrderBy(item => item.Id).ToListAsync();
        var placement = await before.Students.AsNoTracking().SingleAsync();

        var preview = await PreviewAsync(client, _fixture.Data.StudentA.StudentId,
            _fixture.Data.StudentA.BranchId, destination);
        Assert.True(preview.CanTransfer);
        Assert.Equal(950m, preview.OutstandingAmount);
        Assert.Equal(1000m, preview.UnknownLegacyAmount);
        Assert.Equal(100m, preview.LegacyPaymentAmount);
        Assert.Equal(2, preview.Assignments.Count);

        var request = Request(preview, "full-transfer");
        var firstResponse = await ExecuteAsync(client, preview.StudentId, request);
        var repeatResponse = await ExecuteAsync(client, preview.StudentId, request);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, repeatResponse.StatusCode);
        var first = await ReadDataAsync<BalanceTransferResponse>(firstResponse);
        var repeated = await ReadDataAsync<BalanceTransferResponse>(repeatResponse);
        Assert.Equal(first.TransferId, repeated.TransferId);
        Assert.Equal(950m, first.TotalAmount);
        request.SourceBranchId = destination;
        request.DestinationBranchId = _fixture.Data.StudentA.BranchId;
        Assert.Equal(HttpStatusCode.Conflict, (await ExecuteAsync(client, preview.StudentId, request)).StatusCode);

        await using (var verify = _fixture.CreateDbContext())
        {
            Assert.Single(await verify.BalanceTransfers.ToListAsync());
            Assert.Equal(2, await verify.BalanceTransferLines.CountAsync());
            Assert.Equal(950m, await verify.BalanceTransferLines.SumAsync(item => item.Amount));
            Assert.True(await verify.AuditLogs.AnyAsync(item =>
                item.ModuleName == "Finance" && item.ActionName == "BalanceTransfer" &&
                item.EntityId == first.TransferId && item.UserId == _fixture.Data.Users["admin-a"].UserId));
            var after = await verify.StudentFeeAssignments.AsNoTracking().OrderBy(item => item.Id).ToListAsync();
            Assert.Equal(originals.Select(item => (item.Id, item.AssignedAmount, item.PayableStatus, item.IsActive)),
                after.Select(item => (item.Id, item.AssignedAmount, item.PayableStatus, item.IsActive)));
            Assert.Equal(originalOwnership.Select(item => (item.Id, item.BranchId, item.StudentFeeAssignmentId)),
                (await verify.AssignmentOwnerships.AsNoTracking().OrderBy(item => item.Id).ToListAsync())
                    .Select(item => (item.Id, item.BranchId, item.StudentFeeAssignmentId)));
            Assert.Equal(allocationsBefore.Select(item => (item.Id, item.AllocatedAmount)),
                (await verify.PaymentAllocations.AsNoTracking().OrderBy(item => item.Id).ToListAsync())
                    .Select(item => (item.Id, item.AllocatedAmount)));
            var current = await verify.Students.AsNoTracking().SingleAsync();
            Assert.Equal((placement.BranchId, placement.RoomId, placement.BedId, placement.StudentCode),
                (current.BranchId, current.RoomId, current.BedId, current.StudentCode));
        }
        await using (var foreignTenant = _fixture.CreateDbContextForTenant(_fixture.Data.TenantB.TenantId))
        {
            Assert.Empty(await foreignTenant.BalanceTransfers.ToListAsync());
            Assert.Empty(await foreignTenant.BalanceTransferLines.ToListAsync());
        }

        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, 50m)).StatusCode);
        var back = await PreviewAsync(client, preview.StudentId, destination, preview.SourceBranchId);
        Assert.True(back.CanTransfer);
        Assert.Equal(900m, back.OutstandingAmount);
        Assert.Equal(HttpStatusCode.OK, (await ExecuteAsync(client, preview.StudentId, Request(back, "return-transfer"))).StatusCode);
    }

    [Fact]
    public async Task Unattributed_and_mixed_payable_balances_are_rejected()
    {
        await _fixture.ResetAndSeedAsync();
        var destination = await AddBranchAsync("DEST");
        var other = await AddBranchAsync("OTHER");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        await AssignAsync(client, _fixture.Data.StudentA.BranchId, 300m);
        var unattributed = await PreviewAsync(client, _fixture.Data.StudentA.StudentId,
            _fixture.Data.StudentA.BranchId, destination);
        Assert.False(unattributed.CanTransfer);
        Assert.Equal(1000m, unattributed.UnattributedAmount);
        Assert.Equal(HttpStatusCode.Conflict,
            (await ExecuteAsync(client, unattributed.StudentId, Request(unattributed, "unattributed"))).StatusCode);

        await MarkLegacyUnknownAsync();
        await AssignAsync(client, other, 200m);
        var mixed = await PreviewAsync(client, _fixture.Data.StudentA.StudentId,
            _fixture.Data.StudentA.BranchId, destination);
        Assert.False(mixed.CanTransfer);
        Assert.Contains("Mixed ownership", mixed.BlockingReason);
        Assert.Equal(HttpStatusCode.Conflict,
            (await ExecuteAsync(client, mixed.StudentId, Request(mixed, "mixed"))).StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.Empty(await verify.BalanceTransfers.ToListAsync());
        Assert.Empty(await verify.BalanceTransferLines.ToListAsync());
    }

    [Fact]
    public async Task Stale_preview_is_rejected_after_payment()
    {
        await _fixture.ResetAndSeedAsync();
        var destination = await AddBranchAsync("DEST");
        await MarkLegacyUnknownAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        await AssignAsync(client, _fixture.Data.StudentA.BranchId, 300m);
        var preview = await PreviewAsync(client, _fixture.Data.StudentA.StudentId,
            _fixture.Data.StudentA.BranchId, destination);
        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, 50m)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await ExecuteAsync(client, preview.StudentId, Request(preview, "stale"))).StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.Empty(await verify.BalanceTransfers.ToListAsync());
    }

    [Fact]
    public async Task Zero_balance_and_inactive_destination_are_rejected()
    {
        await _fixture.ResetAndSeedAsync();
        var destination = await AddBranchAsync("DEST");
        await MarkLegacyUnknownAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var preview = await PreviewAsync(client, _fixture.Data.StudentA.StudentId,
            _fixture.Data.StudentA.BranchId, destination);
        Assert.False(preview.CanTransfer);
        Assert.Equal(0m, preview.OutstandingAmount);
        Assert.Equal(HttpStatusCode.Conflict,
            (await ExecuteAsync(client, preview.StudentId, Request(preview, "zero"))).StatusCode);
        await using (var setup = _fixture.CreateDbContext())
        {
            var branch = await setup.Branches.SingleAsync(item => item.BranchId == destination);
            branch.IsActive = false;
            await setup.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Conflict, (await client.GetAsync(PreviewUrl(
            preview.StudentId, preview.SourceBranchId, destination))).StatusCode);
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Preview_requires_permission_not_a_controller_role(string username, HttpStatusCode status)
    {
        await _fixture.ResetAndSeedAsync();
        var destination = await AddBranchAsync("DEST");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);
        var response = await client.GetAsync(PreviewUrl(_fixture.Data.StudentA.StudentId,
            _fixture.Data.StudentA.BranchId, destination));
        Assert.Equal(status, response.StatusCode);
    }

    [Fact]
    public async Task Tenant_scoped_permission_can_be_delegated_and_revoked_without_affecting_other_tenants()
    {
        await _fixture.ResetAndSeedAsync();
        var destination = await AddBranchAsync("DEST");
        var accountant = _fixture.Data.Users["accountant-a"];
        User otherAccountant;
        await using (var setup = _fixture.CreateDbContext())
        {
            setup.RolePermissionGrants.Add(new RolePermissionGrant
            {
                TenantId = _fixture.Data.TenantA.TenantId,
                RoleId = accountant.RoleId,
                PermissionCode = PermissionCodes.TransferBalance
            });
            otherAccountant = new User
            {
                TenantId = _fixture.Data.TenantB.TenantId,
                RoleId = accountant.RoleId,
                Username = "accountant-b",
                FullName = "Accountant B",
                PasswordHash = accountant.PasswordHash,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            setup.Users.Add(otherAccountant);
            await setup.SaveChangesAsync();
            otherAccountant.Role = await setup.SystemRoles.SingleAsync(role => role.RoleId == accountant.RoleId);
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var a = await factory.CreateAuthenticatedClientAsync(accountant);
        using var b = await factory.CreateAuthenticatedClientAsync(otherAccountant);
        var url = PreviewUrl(_fixture.Data.StudentA.StudentId, _fixture.Data.StudentA.BranchId, destination);
        Assert.Equal(HttpStatusCode.OK, (await a.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await b.GetAsync(url)).StatusCode);

        await using (var revoke = _fixture.CreateDbContext())
        {
            revoke.RolePermissionGrants.Remove(await revoke.RolePermissionGrants.SingleAsync(item =>
                item.RoleId == accountant.RoleId && item.TenantId == _fixture.Data.TenantA.TenantId));
            await revoke.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await a.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Student_and_branches_are_tenant_scoped()
    {
        await _fixture.ResetAndSeedAsync();
        var destination = await AddBranchAsync("DEST");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(PreviewUrl(
            _fixture.Data.StudentB.StudentId, _fixture.Data.StudentA.BranchId, destination))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(PreviewUrl(
            _fixture.Data.StudentA.StudentId, _fixture.Data.StudentB.BranchId, destination))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(PreviewUrl(
            _fixture.Data.StudentA.StudentId, _fixture.Data.StudentA.BranchId, _fixture.Data.StudentB.BranchId))).StatusCode);
    }

    [Fact]
    public async Task Runtime_role_can_manage_grants_but_cannot_rewrite_transfers_or_update_grants()
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT has_table_privilege('maa_chhatralaya_app', 'public."RolePermissionGrants"', 'SELECT')
               AND has_table_privilege('maa_chhatralaya_app', 'public."RolePermissionGrants"', 'INSERT')
               AND has_table_privilege('maa_chhatralaya_app', 'public."RolePermissionGrants"', 'DELETE')
               AND NOT has_table_privilege('maa_chhatralaya_app', 'public."RolePermissionGrants"', 'UPDATE')
               AND has_table_privilege('maa_chhatralaya_app', 'public."BalanceTransfers"', 'SELECT')
               AND has_table_privilege('maa_chhatralaya_app', 'public."BalanceTransfers"', 'INSERT')
               AND NOT has_table_privilege('maa_chhatralaya_app', 'public."BalanceTransfers"', 'UPDATE')
               AND NOT has_table_privilege('maa_chhatralaya_app', 'public."BalanceTransfers"', 'DELETE')
               AND has_table_privilege('maa_chhatralaya_app', 'public."BalanceTransferLines"', 'SELECT')
               AND has_table_privilege('maa_chhatralaya_app', 'public."BalanceTransferLines"', 'INSERT')
               AND NOT has_table_privilege('maa_chhatralaya_app', 'public."BalanceTransferLines"', 'UPDATE')
               AND NOT has_table_privilege('maa_chhatralaya_app', 'public."BalanceTransferLines"', 'DELETE')
               AND has_sequence_privilege('maa_chhatralaya_app', 'public."BalanceTransfers_Id_seq"', 'USAGE')
               AND has_sequence_privilege('maa_chhatralaya_app', 'public."BalanceTransferLines_Id_seq"', 'USAGE');
            """, connection);
        Assert.True((bool)(await command.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task Concurrent_duplicate_execution_creates_exactly_one_transfer_and_audit()
    {
        await _fixture.ResetAndSeedAsync();
        var destination = await AddBranchAsync("DEST");
        await MarkLegacyUnknownAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        await AssignAsync(client, _fixture.Data.StudentA.BranchId, 300m);
        var preview = await PreviewAsync(client, _fixture.Data.StudentA.StudentId,
            _fixture.Data.StudentA.BranchId, destination);
        var results = await Task.WhenAll(
            ExecuteAsync(client, preview.StudentId, Request(preview, "concurrent")),
            ExecuteAsync(client, preview.StudentId, Request(preview, "concurrent")));
        Assert.All(results, result => Assert.Equal(HttpStatusCode.OK, result.StatusCode));
        var one = await ReadDataAsync<BalanceTransferResponse>(results[0]);
        var two = await ReadDataAsync<BalanceTransferResponse>(results[1]);
        Assert.Equal(one.TransferId, two.TransferId);
        await using var verify = _fixture.CreateDbContext();
        Assert.Single(await verify.BalanceTransfers.ToListAsync());
        Assert.Single(await verify.BalanceTransferLines.ToListAsync());
        Assert.Equal(1, await verify.AuditLogs.CountAsync(item =>
            item.ModuleName == "Finance" && item.ActionName == "BalanceTransfer"));
    }

    [Theory]
    [InlineData("FeeTransactions")]
    [InlineData("StudentFeeAssignments")]
    public async Task Concurrent_financial_write_invalidates_the_preview(string table)
    {
        await _fixture.ResetAndSeedAsync();
        var destination = await AddBranchAsync("DEST");
        await MarkLegacyUnknownAsync();
        var gate = new FinancialWriteGate(table);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var configured = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<HostelDbContext>();
                services.RemoveAll<DbContextOptions<HostelDbContext>>();
                services.AddDbContext<HostelDbContext>(options =>
                    options.UseNpgsql(_fixture.ConnectionString).AddInterceptors(gate));
            }));
        using var client = configured.CreateClient();
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(configured.Services, _fixture.Data.Users["admin-a"]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        await AssignAsync(client, _fixture.Data.StudentA.BranchId, 300m);
        var preview = await PreviewAsync(client, _fixture.Data.StudentA.StudentId,
            _fixture.Data.StudentA.BranchId, destination);
        gate.Arm();
        Task<HttpResponseMessage> writer = table == "FeeTransactions"
            ? PayAsync(client, 50m)
            : AssignAsync(client, _fixture.Data.StudentA.BranchId, 50m);
        try
        {
            await gate.WaitForWriteAsync();
            var transfer = ExecuteAsync(client, preview.StudentId, Request(preview, $"concurrent-{table}"));
            await gate.WaitForContendingLockAsync();
            gate.Release();
            Assert.Equal(HttpStatusCode.OK, (await writer).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await transfer).StatusCode);
        }
        finally
        {
            gate.Release();
        }
        await using var verify = _fixture.CreateDbContext();
        Assert.Empty(await verify.BalanceTransfers.ToListAsync());
    }

    [Fact]
    public async Task Audit_failure_rolls_back_transfer_and_lines()
    {
        await _fixture.ResetAndSeedAsync();
        var destination = await AddBranchAsync("DEST");
        await MarkLegacyUnknownAsync();
        var failure = new AuditFailureInterceptor();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var configured = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<HostelDbContext>();
                services.RemoveAll<DbContextOptions<HostelDbContext>>();
                services.AddDbContext<HostelDbContext>(options =>
                    options.UseNpgsql(_fixture.ConnectionString).AddInterceptors(failure));
            }));
        using var client = configured.CreateClient();
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(configured.Services, _fixture.Data.Users["admin-a"]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        await AssignAsync(client, _fixture.Data.StudentA.BranchId, 300m);
        var preview = await PreviewAsync(client, _fixture.Data.StudentA.StudentId,
            _fixture.Data.StudentA.BranchId, destination);
        failure.Arm();
        Assert.Equal(HttpStatusCode.InternalServerError,
            (await ExecuteAsync(client, preview.StudentId, Request(preview, "audit-failure"))).StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.Empty(await verify.BalanceTransfers.ToListAsync());
        Assert.Empty(await verify.BalanceTransferLines.ToListAsync());
        Assert.False(await verify.AuditLogs.AnyAsync(item =>
            item.ModuleName == "Finance" && item.ActionName == "BalanceTransfer"));
    }

    private async Task<long> AddBranchAsync(string code)
    {
        await using var setup = _fixture.CreateDbContext();
        var branch = new Branch
        {
            TenantId = _fixture.Data.TenantA.TenantId,
            BranchCode = code,
            BranchName = code,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        setup.Branches.Add(branch);
        await setup.SaveChangesAsync();
        return branch.BranchId;
    }

    private async Task MarkLegacyUnknownAsync()
    {
        await using var setup = _fixture.CreateDbContext();
        var legacy = await setup.StudentFeeAssignments.OrderBy(item => item.Id).FirstAsync();
        legacy.PayableStatus = FeeAssignmentPayableStatus.Unknown;
        await setup.SaveChangesAsync();
    }

    private async Task<HttpResponseMessage> AssignAsync(HttpClient client, long branchId, decimal amount)
    {
        var response = await client.PostAsJsonAsync("/api/FeeAssignment", new
        {
            StudentId = _fixture.Data.StudentA.StudentId,
            FeeStructureId = _fixture.Data.FeeStructureA.Id,
            BranchId = branchId,
            AssignedAmount = amount,
            DueDate = DateTime.UtcNow.AddDays(30)
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return response;
    }

    private Task<HttpResponseMessage> PayAsync(HttpClient client, decimal amount) =>
        client.PostAsJsonAsync("/api/FeeCollection/pay", new
        {
            StudentId = _fixture.Data.StudentA.StudentId,
            Amount = amount,
            PaymentMode = "Cash",
            Remarks = "Balance transfer test"
        });

    private static string PreviewUrl(long studentId, long source, long destination) =>
        $"/api/students/{studentId}/balance-transfers/preview?sourceBranchId={source}&destinationBranchId={destination}";

    private static async Task<BalanceTransferPreview> PreviewAsync(HttpClient client, long studentId, long source, long destination)
    {
        var response = await client.GetAsync(PreviewUrl(studentId, source, destination));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync<BalanceTransferPreview>(response);
    }

    private static BalanceTransferRequest Request(BalanceTransferPreview preview, string key) => new()
    {
        SourceBranchId = preview.SourceBranchId,
        DestinationBranchId = preview.DestinationBranchId,
        SnapshotToken = preview.SnapshotToken,
        IdempotencyKey = key
    };

    private static Task<HttpResponseMessage> ExecuteAsync(HttpClient client, long studentId, BalanceTransferRequest request) =>
        client.PostAsJsonAsync($"/api/students/{studentId}/balance-transfers", request);

    private static async Task<T> ReadDataAsync<T>(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<T>>();
        Assert.NotNull(body);
        Assert.NotNull(body.Data);
        return body.Data;
    }

    private sealed class AuditFailureInterceptor : DbCommandInterceptor
    {
        private int _armed;
        public void Arm() => Interlocked.Exchange(ref _armed, 1);

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO \"AuditLogs\"", StringComparison.OrdinalIgnoreCase) &&
                Interlocked.CompareExchange(ref _armed, 0, 1) == 1)
            {
                throw new InvalidOperationException("Injected audit write failure.");
            }
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private sealed class FinancialWriteGate(string table) : DbCommandInterceptor
    {
        private readonly TaskCompletionSource _write = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _contender = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _armed;
        private int _holding;

        public void Arm() => Interlocked.Exchange(ref _armed, 1);
        public Task WaitForWriteAsync() => _write.Task.WaitAsync(TimeSpan.FromSeconds(15));
        public Task WaitForContendingLockAsync() => _contender.Task.WaitAsync(TimeSpan.FromSeconds(15));
        public void Release() => _release.TrySetResult();

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
        {
        if (command.CommandText.Contains($"INSERT INTO \"{table}\"", StringComparison.OrdinalIgnoreCase) &&
            Interlocked.CompareExchange(ref _armed, 0, 1) == 1)
            {
            Interlocked.Exchange(ref _holding, 1);
            _write.TrySetResult();
            await _release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
        }
        else if (Volatile.Read(ref _holding) == 1 &&
                 command.CommandText.Contains("\"Students\"", StringComparison.Ordinal) &&
                 command.CommandText.Contains("FOR UPDATE", StringComparison.OrdinalIgnoreCase))
        {
            _contender.TrySetResult();
        }
        return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
