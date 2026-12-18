using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Data.Common;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class FeeCollectionTenantIsolationTests
{
    private readonly PostgresFixture _fixture;

    public FeeCollectionTenantIsolationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Payment_is_persisted_for_own_tenant_and_history_is_scoped()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var paymentResponse = await client.PostAsJsonAsync(
            "/api/FeeCollection/pay",
            new
            {
                StudentId = _fixture.Data.StudentA.StudentId,
                Amount = 50m,
                PaymentMode = "Cash",
                Remarks = "Integration payment"
            });

        Assert.Equal(HttpStatusCode.OK, paymentResponse.StatusCode);

        var historyResponse = await client.GetAsync(
            $"/api/FeeCollection/student/{_fixture.Data.StudentA.StudentId}");
        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);

        var foreignHistoryResponse = await client.GetAsync(
            $"/api/FeeCollection/student/{_fixture.Data.StudentB.StudentId}");
        Assert.Equal(
            HttpStatusCode.NotFound,
            foreignHistoryResponse.StatusCode);

        await using var context = _fixture.CreateDbContext();
        var payment = await context.FeeTransactions.SingleAsync(
            item => item.Remarks == "Integration payment");

        Assert.Equal(_fixture.Data.TenantA.TenantId, payment.TenantId);
        Assert.Equal(_fixture.Data.StudentA.StudentId, payment.StudentId);
        Assert.Equal(50m, payment.Amount);
    }

    [Fact]
    public async Task Payment_for_foreign_student_is_rejected_without_persistence()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var response = await client.PostAsJsonAsync(
            "/api/FeeCollection/pay",
            new
            {
                StudentId = _fixture.Data.StudentB.StudentId,
                Amount = 50m,
                PaymentMode = "Cash",
                Remarks = "Cross tenant payment"
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        await using var context = _fixture.CreateDbContext();
        Assert.False(await context.FeeTransactions.AnyAsync(
            item => item.Remarks == "Cross tenant payment"));
    }

    [Fact]
    public async Task New_payment_allocates_to_assignment_without_changing_legacy_payment()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var studentId = _fixture.Data.StudentA.StudentId;
        await using var before = _fixture.CreateDbContext();
        var legacy = await before.FeeTransactions.AsNoTracking().SingleAsync();
        var assignment = await before.StudentFeeAssignments.AsNoTracking().SingleAsync();

        var response = await PayAsync(client, studentId, 1000m);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var verify = _fixture.CreateDbContext();
        var payments = await verify.FeeTransactions.OrderBy(item => item.Id).ToListAsync();
        Assert.Equal(2, payments.Count);
        Assert.Null(payments[0].AllocationVersion);
        Assert.Equal(legacy.Id, payments[0].Id);
        Assert.Equal(legacy.Amount, payments[0].Amount);
        Assert.Equal(1, payments[1].AllocationVersion);
        var allocation = Assert.Single(await verify.PaymentAllocations.ToListAsync());
        Assert.Equal(payments[1].Id, allocation.FeeTransactionId);
        Assert.Equal(assignment.Id, allocation.StudentFeeAssignmentId);
        Assert.Equal(1000m, allocation.AllocatedAmount);
        var unchanged = await verify.StudentFeeAssignments.SingleAsync();
        Assert.Equal(assignment.AssignedAmount, unchanged.AssignedAmount);
        Assert.Equal(assignment.EffectiveFrom, unchanged.EffectiveFrom);
        Assert.Equal(assignment.DueDate, unchanged.DueDate);
        Assert.True(await verify.AuditLogs.AnyAsync(log =>
            log.ModuleName == "Fee" && log.ActionName == "Collect" &&
            log.EntityId == payments[1].Id && log.TenantId == _fixture.Data.TenantA.TenantId));
    }

    [Fact]
    public async Task Partial_payments_do_not_exceed_assignment_and_excess_remains_unallocated()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var studentId = _fixture.Data.StudentA.StudentId;

        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, studentId, 300m)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, studentId, 800m)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PayAsync(client, studentId, 50m)).StatusCode);

        await using var verify = _fixture.CreateDbContext();
        var payments = await verify.FeeTransactions.Where(item => item.AllocationVersion == 1)
            .OrderBy(item => item.Id).ToListAsync();
        Assert.Equal(3, payments.Count);
        var allocations = await verify.PaymentAllocations.OrderBy(item => item.Id).ToListAsync();
        Assert.Equal(2, allocations.Count);
        Assert.Equal((payments[0].Id, 300m),
            (allocations[0].FeeTransactionId, allocations[0].AllocatedAmount));
        Assert.Equal((payments[1].Id, 700m),
            (allocations[1].FeeTransactionId, allocations[1].AllocatedAmount));
        Assert.DoesNotContain(allocations, item => item.FeeTransactionId == payments[2].Id);
    }

    [Fact]
    public async Task Payment_is_allocated_fifo_across_assignments_with_id_tie_breaker()
    {
        await _fixture.ResetAndSeedAsync();
        long firstId;
        long secondId;
        long thirdId;
        await using (var setup = _fixture.CreateDbContext())
        {
            var first = await setup.StudentFeeAssignments.SingleAsync();
            var second = new StudentFeeAssignment
            {
                TenantId = first.TenantId,
                StudentId = first.StudentId,
                FeeStructureId = first.FeeStructureId,
                AssignedAmount = 200m,
                EffectiveFrom = first.EffectiveFrom,
                DueDate = first.DueDate,
                IsActive = true,
                CreatedByUserId = first.CreatedByUserId
            };
            var third = new StudentFeeAssignment
            {
                TenantId = first.TenantId,
                StudentId = first.StudentId,
                FeeStructureId = first.FeeStructureId,
                AssignedAmount = 300m,
                EffectiveFrom = first.EffectiveFrom.AddDays(-1),
                DueDate = first.DueDate,
                IsActive = true,
                CreatedByUserId = first.CreatedByUserId
            };
            setup.StudentFeeAssignments.AddRange(second, third);
            await setup.SaveChangesAsync();
            firstId = first.Id;
            secondId = second.Id;
            thirdId = third.Id;
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        Assert.Equal(HttpStatusCode.OK,
            (await PayAsync(client, _fixture.Data.StudentA.StudentId, 1350m)).StatusCode);

        await using var verify = _fixture.CreateDbContext();
        var amounts = await verify.PaymentAllocations.ToDictionaryAsync(
            item => item.StudentFeeAssignmentId, item => item.AllocatedAmount);
        Assert.Equal(3, amounts.Count);
        Assert.Equal(1000m, amounts[firstId]);
        Assert.Equal(50m, amounts[secondId]);
        Assert.Equal(300m, amounts[thirdId]);
    }

    [Fact]
    public async Task Payment_allocations_are_tenant_scoped()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var clientA = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        using var clientB = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-b"]);
        Assert.Equal(HttpStatusCode.NotFound,
            (await PayAsync(clientA, _fixture.Data.StudentB.StudentId, 50m)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await PayAsync(clientA, _fixture.Data.StudentA.StudentId, 50m)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await PayAsync(clientB, _fixture.Data.StudentB.StudentId, 70m)).StatusCode);

        await using var tenantA = _fixture.CreateDbContextForTenant(_fixture.Data.TenantA.TenantId);
        await using var tenantB = _fixture.CreateDbContextForTenant(_fixture.Data.TenantB.TenantId);
        var a = Assert.Single(await tenantA.PaymentAllocations.ToListAsync());
        var b = Assert.Single(await tenantB.PaymentAllocations.ToListAsync());
        Assert.Equal(_fixture.Data.TenantA.TenantId, a.TenantId);
        Assert.Equal(_fixture.Data.TenantB.TenantId, b.TenantId);
        Assert.Equal(50m, a.AllocatedAmount);
        Assert.Equal(70m, b.AllocatedAmount);
        Assert.Equal((await tenantA.StudentFeeAssignments.SingleAsync()).Id, a.StudentFeeAssignmentId);
        Assert.Equal((await tenantB.StudentFeeAssignments.SingleAsync()).Id, b.StudentFeeAssignmentId);
    }

    [Fact]
    public async Task Concurrent_payments_serialize_and_cannot_overallocate()
    {
        await _fixture.ResetAndSeedAsync();
        var gate = new PaymentWriteGate();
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
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(
            configured.Services, _fixture.Data.Users["admin-a"]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        gate.Arm();
        var first = PayAsync(client, _fixture.Data.StudentA.StudentId, 700m);
        Task<HttpResponseMessage>? second = null;
        try
        {
            await gate.WaitForWriteAsync();
            second = PayAsync(client, _fixture.Data.StudentA.StudentId, 700m);
            await gate.WaitForContendingLockAsync();
        }
        finally
        {
            gate.Release();
        }

        Assert.Equal(HttpStatusCode.OK, (await first.WaitAsync(TimeSpan.FromSeconds(15))).StatusCode);
        Assert.NotNull(second);
        Assert.Equal(HttpStatusCode.OK, (await second.WaitAsync(TimeSpan.FromSeconds(15))).StatusCode);
        await using var verify = _fixture.CreateDbContext();
        var allocated = await verify.PaymentAllocations.OrderBy(item => item.Id).ToListAsync();
        Assert.Equal(2, allocated.Count);
        Assert.Equal(700m, allocated[0].AllocatedAmount);
        Assert.Equal(300m, allocated[1].AllocatedAmount);
        Assert.Equal(1400m, await verify.FeeTransactions
            .Where(item => item.AllocationVersion == 1).SumAsync(item => item.Amount));
    }

    [Fact]
    public async Task Fifo_includes_inactive_payable_and_excludes_all_non_payable_statuses()
    {
        await _fixture.ResetAndSeedAsync();
        long payableId;
        await using (var setup = _fixture.CreateDbContext())
        {
            var seed = await setup.StudentFeeAssignments.SingleAsync();
            seed.PayableStatus = FeeAssignmentPayableStatus.Unknown;
            var earlier = seed.EffectiveFrom.AddDays(-1);
            foreach (var status in new[]
            {
                FeeAssignmentPayableStatus.Waived,
                FeeAssignmentPayableStatus.WrittenOff,
                FeeAssignmentPayableStatus.Cancelled
            })
            {
                setup.StudentFeeAssignments.Add(new StudentFeeAssignment
                {
                    TenantId = seed.TenantId,
                    StudentId = seed.StudentId,
                    FeeStructureId = seed.FeeStructureId,
                    AssignedAmount = 100m,
                    EffectiveFrom = earlier,
                    DueDate = seed.DueDate,
                    CreatedByUserId = seed.CreatedByUserId,
                    PayableStatus = status
                });
            }
            var payable = new StudentFeeAssignment
            {
                TenantId = seed.TenantId,
                StudentId = seed.StudentId,
                FeeStructureId = seed.FeeStructureId,
                AssignedAmount = 200m,
                EffectiveFrom = seed.EffectiveFrom.AddDays(1),
                DueDate = seed.DueDate,
                CreatedByUserId = seed.CreatedByUserId,
                IsActive = false,
                PayableStatus = FeeAssignmentPayableStatus.Payable
            };
            setup.StudentFeeAssignments.Add(payable);
            await setup.SaveChangesAsync();
            payableId = payable.Id;
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        Assert.Equal(HttpStatusCode.OK,
            (await PayAsync(client, _fixture.Data.StudentA.StudentId, 300m)).StatusCode);
        await using var verify = _fixture.CreateDbContext();
        var allocation = Assert.Single(await verify.PaymentAllocations.ToListAsync());
        Assert.Equal(payableId, allocation.StudentFeeAssignmentId);
        Assert.Equal(200m, allocation.AllocatedAmount);
        Assert.False((await verify.StudentFeeAssignments.SingleAsync(item => item.Id == payableId)).IsActive);
        Assert.Equal(FeeAssignmentPayableStatus.Unknown,
            (await verify.StudentFeeAssignments.OrderBy(item => item.Id).FirstAsync()).PayableStatus);
    }

    [Fact]
    public async Task Audit_failure_rolls_back_payment_and_allocations()
    {
        await _fixture.ResetAndSeedAsync();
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
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(
            configured.Services, _fixture.Data.Users["admin-a"]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        failure.Arm();

        var response = await PayAsync(client, _fixture.Data.StudentA.StudentId, 100m);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.False(await verify.FeeTransactions.AnyAsync(item => item.AllocationVersion == 1));
        Assert.Empty(await verify.PaymentAllocations.ToListAsync());
        Assert.False(await verify.AuditLogs.AnyAsync(log =>
            log.ModuleName == "Fee" && log.ActionName == "Collect"));
    }

    [Fact]
    public async Task Migration_preserves_legacy_payments_and_marks_existing_assignments_unknown()
    {
        await using var container = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("payment_allocation_migration_test")
            .WithUsername("postgres")
            .WithPassword("integration-test-password")
            .Build();
        await container.StartAsync();
        var options = new DbContextOptionsBuilder<HostelDbContext>()
            .UseNpgsql(container.GetConnectionString()).Options;
        await using var context = new HostelDbContext(options);
        await context.Database.ExecuteSqlRawAsync(
            "CREATE ROLE maa_chhatralaya_app NOLOGIN; CREATE EXTENSION IF NOT EXISTS btree_gist;");
        await context.Database.MigrateAsync("20261214042430_AddStaffDeactivation");
        await context.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "StudentFeeAssignments"
                ("Id", "TenantId", "StudentId", "FeeStructureId", "AssignedAmount",
                 "EffectiveFrom", "IsActive", "DueDate", "CreatedByUserId")
            VALUES (71, 1, 1, 1, 1000, now(), true, now(), 1);
            INSERT INTO "FeeTransactions"
                ("Id", "TenantId", "StudentId", "Amount", "PaymentDate", "PaymentMode", "Remarks", "CreatedAt")
            VALUES (81, 1, 1, 500, now(), 'Cash', 'legacy', now());
            INSERT INTO system_roles
                ("RoleId", "TenantId", "RoleCode", "RoleName", "Permissions", "IsSystemRole", "CreatedAt")
            VALUES
                (11, NULL, 'ADMIN', 'Admin', '{{}}', true, now()),
                (12, NULL, 'SUPER_ADMIN', 'Super Admin', '{{}}', true, now()),
                (13, NULL, 'ACCOUNTANT', 'Accountant', '{{}}', true, now()),
                (14, 1, 'ADMIN', 'Tenant Admin', '{{}}', true, now()),
                (15, NULL, 'ADMIN', 'Custom Admin', '{{}}', false, now());
            """);

        await context.Database.MigrateAsync();

        var legacyAssignment = await context.StudentFeeAssignments.IgnoreQueryFilters().SingleAsync();
        var legacyPayment = await context.FeeTransactions.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(FeeAssignmentPayableStatus.Unknown, legacyAssignment.PayableStatus);
        Assert.Equal(1000m, legacyAssignment.AssignedAmount);
        Assert.Null(legacyPayment.AllocationVersion);
        Assert.Equal(500m, legacyPayment.Amount);
        Assert.Empty(await context.PaymentAllocations.IgnoreQueryFilters().ToListAsync());
        Assert.Empty(await context.AssignmentOwnerships.IgnoreQueryFilters().ToListAsync());
        var permissionRoles = await context.RolePermissionGrants.AsNoTracking()
            .Where(item => item.PermissionCode == "finance.balance-transfer")
            .OrderBy(item => item.RoleId).Select(item => item.RoleId).ToListAsync();
        Assert.Equal(new long[] { 11, 12 }, permissionRoles);
        var reportingRoles = await context.RolePermissionGrants.AsNoTracking()
            .Where(item => item.PermissionCode == "finance.reporting.read")
            .OrderBy(item => item.RoleId).Select(item => item.RoleId).ToListAsync();
        Assert.Equal(new long[] { 11, 12 }, reportingRoles);
        var managementRoles = await context.RolePermissionGrants.AsNoTracking()
            .Where(item => item.PermissionCode == "rbac.roles.manage")
            .OrderBy(item => item.RoleId).Select(item => item.RoleId).ToListAsync();
        Assert.Equal(new long[] { 11, 12 }, managementRoles);
        Assert.Equal(19, await context.PermissionDefinitions.CountAsync());

        await context.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "StudentFeeAssignments"
                ("TenantId", "StudentId", "FeeStructureId", "AssignedAmount",
                 "EffectiveFrom", "IsActive", "DueDate", "CreatedByUserId")
            VALUES (1, 1, 1, 200, now(), true, now(), 1);
            """);
        var statuses = await context.StudentFeeAssignments.IgnoreQueryFilters()
            .AsNoTracking().OrderBy(item => item.Id).Select(item => item.PayableStatus).ToListAsync();
        Assert.Contains(FeeAssignmentPayableStatus.Payable, statuses);
    }

    private static Task<HttpResponseMessage> PayAsync(HttpClient client, long studentId, decimal amount) =>
        client.PostAsJsonAsync("/api/FeeCollection/pay", new
        {
            StudentId = studentId,
            Amount = amount,
            PaymentMode = "Cash",
            Remarks = "Allocation test"
        });

    private sealed class PaymentWriteGate : DbCommandInterceptor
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
            if (command.CommandText.Contains("INSERT INTO \"FeeTransactions\"", StringComparison.OrdinalIgnoreCase) &&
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
}
