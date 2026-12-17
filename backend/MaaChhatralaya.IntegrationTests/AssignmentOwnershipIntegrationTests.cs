using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MaaChhatralaya.Domain.Entities;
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
public sealed class AssignmentOwnershipIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public AssignmentOwnershipIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Assignment_creates_ownership_and_audit_without_attributing_existing_assignments()
    {
        await _fixture.ResetAndSeedAsync();
        long owningBranchId;
        await using (var setup = _fixture.CreateDbContext())
        {
            var branch = new Branch
            {
                TenantId = _fixture.Data.TenantA.TenantId,
                BranchCode = "OWNING",
                BranchName = "Owning branch",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            setup.Branches.Add(branch);
            await setup.SaveChangesAsync();
            owningBranchId = branch.BranchId;
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["accountant-a"]);
        Assert.Equal(HttpStatusCode.OK, (await AssignAsync(client, owningBranchId)).StatusCode);

        await using var verify = _fixture.CreateDbContext();
        var assignments = await verify.StudentFeeAssignments.OrderBy(item => item.Id).ToListAsync();
        Assert.Equal(2, assignments.Count);
        var ownership = Assert.Single(await verify.AssignmentOwnerships.ToListAsync());
        Assert.Equal(assignments[1].Id, ownership.StudentFeeAssignmentId);
        Assert.NotEqual(assignments[0].Id, ownership.StudentFeeAssignmentId);
        Assert.Equal(_fixture.Data.TenantA.TenantId, ownership.TenantId);
        Assert.Equal(owningBranchId, ownership.BranchId);
        Assert.NotEqual(_fixture.Data.StudentA.BranchId, ownership.BranchId);
        Assert.Equal(_fixture.Data.Users["accountant-a"].UserId, ownership.CreatedByUserId);
        Assert.Equal(assignments[1].EffectiveFrom, ownership.CreatedAt);
        Assert.True(await verify.AuditLogs.AnyAsync(item =>
            item.EntityId == assignments[1].Id &&
            item.ModuleName == "Fee" && item.ActionName == "Assign" &&
            item.UserId == ownership.CreatedByUserId &&
            item.Description.Contains($"owning branch {owningBranchId}")));
    }

    [Fact]
    public async Task Missing_foreign_and_inactive_branches_are_rejected_without_writes()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var setup = _fixture.CreateDbContext())
        {
            var branch = await setup.Branches.SingleAsync();
            branch.IsActive = false;
            await setup.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var missing = await client.PostAsJsonAsync("/api/FeeAssignment", new
        {
            StudentId = _fixture.Data.StudentA.StudentId,
            FeeStructureId = _fixture.Data.FeeStructureA.Id,
            AssignedAmount = 300m,
            DueDate = DateTime.UtcNow.AddDays(30)
        });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AssignAsync(client, 0)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AssignAsync(client, _fixture.Data.StudentB.BranchId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AssignAsync(client, long.MaxValue)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await AssignAsync(client, _fixture.Data.StudentA.BranchId)).StatusCode);

        await using var verify = _fixture.CreateDbContext();
        Assert.Single(await verify.StudentFeeAssignments.ToListAsync());
        Assert.Empty(await verify.AssignmentOwnerships.ToListAsync());
        Assert.False(await verify.AuditLogs.AnyAsync(item => item.ModuleName == "Fee" && item.ActionName == "Assign"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public async Task Negative_assigned_amount_is_rejected_without_writes(double amount)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["accountant-a"]);

        var response = await AssignAsync(client, _fixture.Data.StudentA.BranchId, (decimal)amount);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.Single(await verify.StudentFeeAssignments.ToListAsync());
        Assert.Empty(await verify.AssignmentOwnerships.ToListAsync());
        Assert.False(await verify.AuditLogs.AnyAsync(item => item.ModuleName == "Fee" && item.ActionName == "Assign"));
    }

    [Fact]
    public async Task Negative_assigned_amount_does_not_break_financial_reads()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-a"]);
        var studentId = _fixture.Data.StudentA.StudentId;

        Assert.Equal(HttpStatusCode.Conflict,
            (await AssignAsync(client, _fixture.Data.StudentA.BranchId, -1m)).StatusCode);

        foreach (var path in new[]
        {
            "/api/Dashboard/summary",
            "/api/Dashboard/outstanding-fees",
            "/api/Report/fees",
            "/api/Report/defaulters",
            "/api/Report/branch-outstanding",
            $"/api/Finance/student/{studentId}"
        })
        {
            var read = await client.GetAsync(path);
            Assert.True(read.StatusCode == HttpStatusCode.OK, $"{path} returned {(int)read.StatusCode}");
        }

        var payment = await client.PostAsJsonAsync("/api/FeeCollection/pay", new
        {
            StudentId = studentId,
            Amount = 100m,
            PaymentMode = "Cash",
            Remarks = "Payment after rejected negative assignment"
        });
        Assert.Equal(HttpStatusCode.OK, payment.StatusCode);
    }

    [Fact]
    public async Task Zero_assigned_amount_behaviour_is_unchanged()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["accountant-a"]);

        var response = await AssignAsync(client, _fixture.Data.StudentA.BranchId, 0m);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.Equal(2, await verify.StudentFeeAssignments.CountAsync());
        Assert.Single(await verify.AssignmentOwnerships.ToListAsync());
    }

    [Fact]
    public async Task Runtime_role_can_read_and_insert_ownership_but_cannot_mutate_it()
    {
        await using var connection = new NpgsqlConnection(_fixture.RuntimeConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT has_table_privilege(current_user, 'public."AssignmentOwnerships"', 'SELECT'),
                   has_table_privilege(current_user, 'public."AssignmentOwnerships"', 'INSERT'),
                   has_table_privilege(current_user, 'public."AssignmentOwnerships"', 'UPDATE'),
                   has_table_privilege(current_user, 'public."AssignmentOwnerships"', 'DELETE'),
                   has_sequence_privilege(current_user, 'public."AssignmentOwnerships_Id_seq"', 'USAGE');
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.True(reader.GetBoolean(0));
        Assert.True(reader.GetBoolean(1));
        Assert.False(reader.GetBoolean(2));
        Assert.False(reader.GetBoolean(3));
        Assert.True(reader.GetBoolean(4));
    }

    [Fact]
    public async Task Assignment_and_payment_serialize_and_fifo_includes_new_assignment()
    {
        await _fixture.ResetAndSeedAsync();
        var gate = new AssignmentWriteGate();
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
        var assignment = AssignAsync(client, _fixture.Data.StudentA.BranchId);
        Task<HttpResponseMessage>? payment = null;
        try
        {
            await gate.WaitForWriteAsync();
            payment = client.PostAsJsonAsync("/api/FeeCollection/pay", new
            {
                StudentId = _fixture.Data.StudentA.StudentId,
                Amount = 1100m,
                PaymentMode = "Cash",
                Remarks = "Ownership concurrency test"
            });
            await gate.WaitForContendingLockAsync();
        }
        finally
        {
            gate.Release();
        }

        Assert.Equal(HttpStatusCode.OK, (await assignment.WaitAsync(TimeSpan.FromSeconds(15))).StatusCode);
        Assert.NotNull(payment);
        Assert.Equal(HttpStatusCode.OK, (await payment.WaitAsync(TimeSpan.FromSeconds(15))).StatusCode);
        await using var verify = _fixture.CreateDbContext();
        var assignments = await verify.StudentFeeAssignments.OrderBy(item => item.EffectiveFrom)
            .ThenBy(item => item.Id).ToListAsync();
        var allocations = await verify.PaymentAllocations
            .ToDictionaryAsync(item => item.StudentFeeAssignmentId, item => item.AllocatedAmount);
        Assert.Equal(1000m, allocations[assignments[0].Id]);
        Assert.Equal(100m, allocations[assignments[1].Id]);
        Assert.Equal(assignments[1].Id, (await verify.AssignmentOwnerships.SingleAsync()).StudentFeeAssignmentId);
    }

    [Fact]
    public async Task Ownership_is_tenant_filtered_and_cross_tenant_links_are_rejected_by_database()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var tenantA = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        using var tenantB = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-b"]);
        Assert.Equal(HttpStatusCode.OK, (await AssignAsync(tenantA, _fixture.Data.StudentA.BranchId)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await tenantB.PostAsJsonAsync("/api/FeeAssignment", new
        {
            StudentId = _fixture.Data.StudentB.StudentId,
            FeeStructureId = _fixture.Data.FeeStructureB.Id,
            BranchId = _fixture.Data.StudentB.BranchId,
            AssignedAmount = 300m,
            DueDate = DateTime.UtcNow.AddDays(30)
        })).StatusCode);

        long assignmentA;
        long ownedAssignmentA;
        long assignmentB;
        await using (var a = _fixture.CreateDbContextForTenant(_fixture.Data.TenantA.TenantId))
        {
            var owner = Assert.Single(await a.AssignmentOwnerships.ToListAsync());
            ownedAssignmentA = owner.StudentFeeAssignmentId;
            assignmentA = (await a.StudentFeeAssignments.SingleAsync(
                item => item.Id != ownedAssignmentA)).Id;
            Assert.Equal(_fixture.Data.StudentA.BranchId, owner.BranchId);
        }
        await using (var b = _fixture.CreateDbContextForTenant(_fixture.Data.TenantB.TenantId))
        {
            var owner = await b.AssignmentOwnerships.SingleAsync();
            Assert.Equal(_fixture.Data.StudentB.BranchId, owner.BranchId);
            assignmentB = (await b.StudentFeeAssignments.SingleAsync(
                item => item.Id != owner.StudentFeeAssignmentId)).Id;
            Assert.False(await b.AssignmentOwnerships.AnyAsync(item => item.StudentFeeAssignmentId == assignmentA));
        }
        await using (var noTenant = _fixture.CreateDbContextForTenant(0))
        {
            Assert.Empty(await noTenant.AssignmentOwnerships.ToListAsync());
        }

        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await using var wrongBranch = new NpgsqlCommand(
            """
            INSERT INTO "AssignmentOwnerships"
                ("TenantId", "StudentFeeAssignmentId", "BranchId", "CreatedAt", "CreatedByUserId")
            VALUES (@tenant, @assignment, @branch, now(), @user);
            """, connection);
        wrongBranch.Parameters.AddWithValue("tenant", _fixture.Data.TenantA.TenantId);
        wrongBranch.Parameters.AddWithValue("assignment", assignmentA);
        wrongBranch.Parameters.AddWithValue("branch", _fixture.Data.StudentB.BranchId);
        wrongBranch.Parameters.AddWithValue("user", _fixture.Data.Users["admin-a"].UserId);
        var exception = await Assert.ThrowsAsync<PostgresException>(() => wrongBranch.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, exception.SqlState);

        wrongBranch.Parameters["assignment"].Value = assignmentB;
        wrongBranch.Parameters["branch"].Value = _fixture.Data.StudentA.BranchId;
        var foreignAssignment = await Assert.ThrowsAsync<PostgresException>(() => wrongBranch.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, foreignAssignment.SqlState);

        wrongBranch.Parameters["assignment"].Value = ownedAssignmentA;
        wrongBranch.Parameters["branch"].Value = _fixture.Data.StudentA.BranchId;
        var duplicate = await Assert.ThrowsAsync<PostgresException>(() => wrongBranch.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.UniqueViolation, duplicate.SqlState);
    }

    [Theory]
    [InlineData("AssignmentOwnerships")]
    [InlineData("AuditLogs")]
    public async Task Ownership_or_audit_failure_rolls_back_the_assignment(string failingTable)
    {
        await _fixture.ResetAndSeedAsync();
        var failure = new InsertFailureInterceptor(failingTable);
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

        Assert.Equal(HttpStatusCode.InternalServerError,
            (await AssignAsync(client, _fixture.Data.StudentA.BranchId)).StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.Single(await verify.StudentFeeAssignments.ToListAsync());
        Assert.Empty(await verify.AssignmentOwnerships.ToListAsync());
        Assert.False(await verify.AuditLogs.AnyAsync(item => item.ModuleName == "Fee" && item.ActionName == "Assign"));
    }

    private Task<HttpResponseMessage> AssignAsync(HttpClient client, long branchId, decimal amount = 300m) =>
        client.PostAsJsonAsync("/api/FeeAssignment", new
        {
            StudentId = _fixture.Data.StudentA.StudentId,
            FeeStructureId = _fixture.Data.FeeStructureA.Id,
            BranchId = branchId,
            AssignedAmount = amount,
            DueDate = DateTime.UtcNow.AddDays(30)
        });

    private sealed class InsertFailureInterceptor(string table) : DbCommandInterceptor
    {
        private int _armed;

        public void Arm() => Interlocked.Exchange(ref _armed, 1);

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains($"INSERT INTO \"{table}\"", StringComparison.OrdinalIgnoreCase) &&
                Interlocked.CompareExchange(ref _armed, 0, 1) == 1)
            {
                throw new InvalidOperationException("Injected write failure.");
            }
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

    }

    private sealed class AssignmentWriteGate : DbCommandInterceptor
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
            if (command.CommandText.Contains("INSERT INTO \"StudentFeeAssignments\"", StringComparison.OrdinalIgnoreCase) &&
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
