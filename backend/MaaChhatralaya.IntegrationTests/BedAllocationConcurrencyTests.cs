using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.API.Middlewares;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class BedAllocationConcurrencyTests
{
    private readonly PostgresFixture _fixture;

    public BedAllocationConcurrencyTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Competing_allocations_create_only_one_active_allocation(bool sameStudent)
    {
        await _fixture.ResetAndSeedAsync();
        var (otherStudentId, otherBedId) = await AddStudentAndBedAsync();
        var studentId = _fixture.Data.StudentA.StudentId;
        var bedId = _fixture.Data.AvailableBedA.BedId;
        var gate = new WriteGate("INSERT INTO \"BedAllocations\"",
            sameStudent ? "\"Students\"" : "\"Beds\"");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var configuredFactory = CreateInterceptedFactory(factory, gate);
        using var client = await CreateAuthenticatedClientAsync(configuredFactory);

        gate.Arm();
        var first = AllocateAsync(client, studentId, bedId);
        Task<HttpResponseMessage>? second = null;
        try
        {
            await gate.WaitForWriteAsync();
            second = AllocateAsync(
                client,
                sameStudent ? studentId : otherStudentId,
                sameStudent ? otherBedId : bedId);
            await gate.WaitForContendingLockAsync();
        }
        finally
        {
            gate.Release();
        }

        Assert.Equal(HttpStatusCode.OK, (await first.WaitAsync(TimeSpan.FromSeconds(15))).StatusCode);
        Assert.NotNull(second);
        Assert.Equal(HttpStatusCode.Conflict, (await second.WaitAsync(TimeSpan.FromSeconds(15))).StatusCode);
        await using var verify = _fixture.CreateDbContext();
        var allocations = await verify.BedAllocations.Where(item => item.IsActive).ToListAsync();
        var allocation = Assert.Single(allocations);
        Assert.Equal(studentId, allocation.StudentId);
        Assert.Equal(bedId, allocation.BedId);
        Assert.True((await verify.Beds.SingleAsync(item => item.BedId == bedId)).IsOccupied);
        Assert.False((await verify.Beds.SingleAsync(item => item.BedId == otherBedId)).IsOccupied);
    }

    [Fact]
    public async Task Deactivation_waits_for_allocation_and_rejects_the_active_allocation()
    {
        await _fixture.ResetAndSeedAsync();
        var studentId = _fixture.Data.StudentA.StudentId;
        var bedId = _fixture.Data.AvailableBedA.BedId;
        var gate = new WriteGate("INSERT INTO \"BedAllocations\"", "\"Students\"");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var configuredFactory = CreateInterceptedFactory(factory, gate);
        using var client = await CreateAuthenticatedClientAsync(configuredFactory);

        gate.Arm();
        var allocation = AllocateAsync(client, studentId, bedId);
        Task<HttpResponseMessage>? deactivation = null;
        try
        {
            await gate.WaitForWriteAsync();
            deactivation = client.PatchAsync($"/api/Student/{studentId}/deactivate", null);
            await gate.WaitForContendingLockAsync();
        }
        finally
        {
            gate.Release();
        }

        Assert.Equal(HttpStatusCode.OK,
            (await allocation.WaitAsync(TimeSpan.FromSeconds(15))).StatusCode);
        Assert.NotNull(deactivation);
        Assert.Equal(HttpStatusCode.Conflict,
            (await deactivation.WaitAsync(TimeSpan.FromSeconds(15))).StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.True((await verify.Students.SingleAsync()).IsActive);
        Assert.True((await verify.BedAllocations.SingleAsync()).IsActive);
        Assert.True((await verify.Beds.SingleAsync(item => item.BedId == bedId)).IsOccupied);
    }

    [Fact]
    public async Task Allocation_waits_for_deactivation_and_rejects_the_inactive_student()
    {
        await _fixture.ResetAndSeedAsync();
        var studentId = _fixture.Data.StudentA.StudentId;
        var bedId = _fixture.Data.AvailableBedA.BedId;
        var gate = new WriteGate("INSERT INTO \"AuditLogs\"", "\"Students\"");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var configuredFactory = CreateInterceptedFactory(factory, gate);
        using var client = await CreateAuthenticatedClientAsync(configuredFactory);

        gate.Arm();
        var deactivation = client.PatchAsync($"/api/Student/{studentId}/deactivate", null);
        Task<HttpResponseMessage>? allocation = null;
        try
        {
            await gate.WaitForWriteAsync();
            allocation = AllocateAsync(client, studentId, bedId);
            await gate.WaitForContendingLockAsync();
        }
        finally
        {
            gate.Release();
        }

        Assert.Equal(HttpStatusCode.OK,
            (await deactivation.WaitAsync(TimeSpan.FromSeconds(15))).StatusCode);
        Assert.NotNull(allocation);
        Assert.Equal(HttpStatusCode.Conflict,
            (await allocation.WaitAsync(TimeSpan.FromSeconds(15))).StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.False((await verify.Students.SingleAsync()).IsActive);
        Assert.Empty(await verify.BedAllocations.ToListAsync());
        Assert.False((await verify.Beds.SingleAsync(item => item.BedId == bedId)).IsOccupied);
    }

    [Fact]
    public async Task Audit_failure_rolls_back_student_deactivation()
    {
        await _fixture.ResetAndSeedAsync();
        var failure = new AuditFailureInterceptor();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var configuredFactory = CreateInterceptedFactory(factory, failure);
        using var client = await CreateAuthenticatedClientAsync(configuredFactory);
        var studentId = _fixture.Data.StudentA.StudentId;

        failure.Arm();
        var response = await client.PatchAsync($"/api/Student/{studentId}/deactivate", null);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.True((await verify.Students.SingleAsync()).IsActive);
        Assert.False(await verify.AuditLogs.AnyAsync(item =>
            item.ModuleName == "Student" && item.ActionName == "Deactivate"));
    }

    [Fact]
    public async Task Concurrent_profile_edit_does_not_restore_deactivated_student()
    {
        await _fixture.ResetAndSeedAsync();
        var studentId = _fixture.Data.StudentA.StudentId;
        var gate = new WriteGate("UPDATE \"Students\"", "\"Students\"");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var configuredFactory = CreateInterceptedFactory(factory, gate);
        using var client = await CreateAuthenticatedClientAsync(configuredFactory);

        gate.Arm();
        var update = client.PutAsJsonAsync($"/api/Student/{studentId}", new
        {
            FullName = "Updated Name",
            MobileNumber = "1234567890",
            Email = "updated@example.com",
            Address = "Updated Address"
        });
        try
        {
            await gate.WaitForWriteAsync();
            var deactivation = await client.PatchAsync(
                $"/api/Student/{studentId}/deactivate", null);
            Assert.Equal(HttpStatusCode.OK, deactivation.StatusCode);
        }
        finally
        {
            gate.Release();
        }

        Assert.Equal(HttpStatusCode.OK,
            (await update.WaitAsync(TimeSpan.FromSeconds(15))).StatusCode);
        await using var verify = _fixture.CreateDbContext();
        var student = await verify.Students.SingleAsync();
        Assert.False(student.IsActive);
        Assert.Equal("Updated Name", student.FullName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Checkout_serializes_with_competing_operations(bool duplicateCheckout)
    {
        await _fixture.ResetAndSeedAsync();
        var (otherStudentId, _) = await AddStudentAndBedAsync();
        var studentId = _fixture.Data.StudentA.StudentId;
        var bedId = _fixture.Data.AvailableBedA.BedId;
        var gate = new WriteGate("UPDATE \"BedAllocations\"",
            duplicateCheckout ? "\"Students\"" : "\"Beds\"");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var configuredFactory = CreateInterceptedFactory(factory, gate);
        using var client = await CreateAuthenticatedClientAsync(configuredFactory);
        Assert.Equal(HttpStatusCode.OK, (await AllocateAsync(client, studentId, bedId)).StatusCode);

        gate.Arm();
        var checkout = CheckoutAsync(client, studentId);
        Task<HttpResponseMessage>? competing = null;
        try
        {
            await gate.WaitForWriteAsync();
            competing = duplicateCheckout
                ? CheckoutAsync(client, studentId)
                : AllocateAsync(client, otherStudentId, bedId);
            await gate.WaitForContendingLockAsync();
        }
        finally
        {
            gate.Release();
        }

        Assert.Equal(HttpStatusCode.OK, (await checkout.WaitAsync(TimeSpan.FromSeconds(15))).StatusCode);
        Assert.NotNull(competing);
        var competingResponse = await competing.WaitAsync(TimeSpan.FromSeconds(15));
        Assert.Equal(duplicateCheckout ? HttpStatusCode.NotFound : HttpStatusCode.OK,
            competingResponse.StatusCode);

        await using var verify = _fixture.CreateDbContext();
        var active = await verify.BedAllocations.Where(item => item.IsActive).ToListAsync();
        if (duplicateCheckout)
        {
            Assert.Empty(active);
        }
        else
        {
            Assert.Equal(otherStudentId, Assert.Single(active).StudentId);
        }
        Assert.Equal(!duplicateCheckout,
            (await verify.Beds.SingleAsync(item => item.BedId == bedId)).IsOccupied);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Audit_failure_rolls_back_allocation_and_occupancy(bool checkout)
    {
        await _fixture.ResetAndSeedAsync();
        var failure = new AuditFailureInterceptor();
        var exceptionLogger = new ExceptionCaptureLogger();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var configuredFactory = CreateInterceptedFactory(factory, failure, exceptionLogger);
        using var client = await CreateAuthenticatedClientAsync(configuredFactory);

        var studentId = _fixture.Data.StudentA.StudentId;
        var bedId = _fixture.Data.AvailableBedA.BedId;
        if (checkout)
        {
            Assert.Equal(HttpStatusCode.OK, (await AllocateAsync(client, studentId, bedId)).StatusCode);
        }

        failure.Arm();
        var response = checkout
            ? await CheckoutAsync(client, studentId)
            : await AllocateAsync(client, studentId, bedId);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(error.GetProperty("Success").GetBoolean());
        Assert.Equal("An unexpected error occurred.", error.GetProperty("Message").GetString());
        Assert.Equal("INTERNAL_SERVER_ERROR", error.GetProperty("ErrorCode").GetString());
        var traceId = error.GetProperty("TraceId").GetString();
        Assert.False(string.IsNullOrWhiteSpace(traceId));
        Assert.Equal(JsonValueKind.Null, error.GetProperty("Details").ValueKind);
        Assert.NotNull(exceptionLogger.Exception);
        Assert.Equal(traceId, exceptionLogger.TraceId);

        await using var verify = _fixture.CreateDbContext();
        var allocations = await verify.BedAllocations.ToListAsync();
        if (checkout)
        {
            var allocation = Assert.Single(allocations);
            Assert.True(allocation.IsActive);
            Assert.Null(allocation.ReleasedDate);
        }
        else
        {
            Assert.Empty(allocations);
        }
        Assert.Equal(checkout, (await verify.Beds.SingleAsync(item => item.BedId == bedId)).IsOccupied);
        Assert.Equal(checkout ? 1 : 0,
            await verify.AuditLogs.CountAsync(item => item.ModuleName == "BedAllocation"));
    }

    [Fact]
    public async Task Vacant_flag_does_not_allow_a_bed_with_an_active_allocation()
    {
        await _fixture.ResetAndSeedAsync();
        var (otherStudentId, _) = await AddStudentAndBedAsync();
        var bedId = _fixture.Data.AvailableBedA.BedId;
        await using (var context = _fixture.CreateDbContext())
        {
            context.BedAllocations.Add(new BedAllocation
            {
                TenantId = _fixture.Data.TenantA.TenantId,
                StudentId = otherStudentId,
                BedId = bedId,
                IsActive = true,
                AllocatedDate = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var response = await AllocateAsync(client, _fixture.Data.StudentA.StudentId, bedId);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("BUSINESS_RULE", error.GetProperty("ErrorCode").GetString());
        Assert.Equal("Bed is already occupied.", error.GetProperty("Message").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("TraceId").GetString()));

        await using var verify = _fixture.CreateDbContext();
        Assert.Equal(otherStudentId, (await verify.BedAllocations.SingleAsync()).StudentId);
        Assert.False((await verify.Beds.SingleAsync(item => item.BedId == bedId)).IsOccupied);
    }

    [Fact]
    public async Task Checkout_does_not_free_a_bed_with_multiple_existing_allocations()
    {
        await _fixture.ResetAndSeedAsync();
        var (otherStudentId, _) = await AddStudentAndBedAsync();
        var bedId = _fixture.Data.AvailableBedA.BedId;
        var studentId = _fixture.Data.StudentA.StudentId;
        // Legacy corruption the indexes now prevent: seed it to keep exercising the defensive check.
        await _fixture.AllowDuplicateActiveAllocationsAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            context.BedAllocations.AddRange(
                new BedAllocation
                {
                    TenantId = _fixture.Data.TenantA.TenantId,
                    StudentId = studentId,
                    BedId = bedId,
                    IsActive = true,
                    AllocatedDate = DateTime.UtcNow
                },
                new BedAllocation
                {
                    TenantId = _fixture.Data.TenantA.TenantId,
                    StudentId = otherStudentId,
                    BedId = bedId,
                    IsActive = true,
                    AllocatedDate = DateTime.UtcNow
                });
            (await context.Beds.SingleAsync(item => item.BedId == bedId)).IsOccupied = true;
            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var response = await CheckoutAsync(client, studentId);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        await using var verify = _fixture.CreateDbContext();
        Assert.Equal(2, await verify.BedAllocations.CountAsync(item => item.IsActive));
        Assert.True((await verify.Beds.SingleAsync(item => item.BedId == bedId)).IsOccupied);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Stale_bed_write_does_not_restore_occupancy(bool deactivate)
    {
        await _fixture.ResetAndSeedAsync();
        var bedId = _fixture.Data.AvailableBedA.BedId;
        await using var staleContext = _fixture.CreateDbContext();
        var staleBed = await staleContext.Beds.SingleAsync(item => item.BedId == bedId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        Assert.Equal(HttpStatusCode.OK,
            (await AllocateAsync(client, _fixture.Data.StudentA.StudentId, bedId)).StatusCode);

        var repository = new BedRepository(staleContext);
        if (deactivate)
        {
            await repository.DeactivateAsync(staleBed);
        }
        else
        {
            staleBed.BedNumber = "Renamed bed";
            await repository.UpdateAsync(staleBed);
        }
        await repository.SaveChangesAsync();

        await using var verify = _fixture.CreateDbContext();
        var bed = await verify.Beds.SingleAsync(item => item.BedId == bedId);
        Assert.True(bed.IsOccupied);
        if (deactivate)
        {
            Assert.False(bed.IsActive);
        }
        else
        {
            Assert.Equal("Renamed bed", bed.BedNumber);
        }
    }

    private async Task<(long StudentId, long BedId)> AddStudentAndBedAsync()
    {
        await using var context = _fixture.CreateDbContext();
        var source = _fixture.Data.StudentA;
        var student = new Student
        {
            TenantId = source.TenantId,
            StudentCode = "SEED-STU-000002",
            BranchId = source.BranchId,
            RoomId = source.RoomId,
            BedId = source.BedId,
            FullName = "Second student",
            MobileNumber = "9000000099",
            Email = "second@integration.test",
            Address = "Integration test address",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var bed = new Bed
        {
            TenantId = source.TenantId,
            RoomId = source.RoomId,
            BedNumber = "Additional bed",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Students.Add(student);
        context.Beds.Add(bed);
        await context.SaveChangesAsync();
        return (student.StudentId, bed.BedId);
    }

    private WebApplicationFactory<Program> CreateInterceptedFactory(
        ApiFactory factory,
        IInterceptor interceptor,
        ILogger<ExceptionMiddleware>? exceptionLogger = null)
    {
        return factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<HostelDbContext>();
                services.RemoveAll<DbContextOptions<HostelDbContext>>();
                services.AddDbContext<HostelDbContext>(options => options
                    .UseNpgsql(_fixture.ConnectionString)
                    .AddInterceptors(interceptor));
                if (exceptionLogger is not null)
                {
                    services.AddSingleton(exceptionLogger);
                }
            }));
    }

    private sealed class ExceptionCaptureLogger : ILogger<ExceptionMiddleware>
    {
        public Exception? Exception { get; private set; }
        public string? TraceId { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Error;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Error)
            {
                Exception = exception;
                if (state is IEnumerable<KeyValuePair<string, object?>> properties)
                {
                    TraceId = properties.FirstOrDefault(item => item.Key == "TraceId").Value?.ToString();
                }
            }
        }
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(
        WebApplicationFactory<Program> factory)
    {
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(
            factory.Services, _fixture.Data.Users["admin-a"]);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static Task<HttpResponseMessage> AllocateAsync(
        HttpClient client, long studentId, long bedId) =>
        client.PostAsync($"/api/BedAllocation/allocate?studentId={studentId}&bedId={bedId}", null);

    private static Task<HttpResponseMessage> CheckoutAsync(HttpClient client, long studentId) =>
        client.PostAsync($"/api/BedAllocation/checkout?studentId={studentId}", null);

    private sealed class WriteGate : DbCommandInterceptor
    {
        private readonly string _write;
        private readonly string _contendedTable;
        private readonly TaskCompletionSource _writeReached =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _lockReached =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _armed;
        private int _holding;

        public WriteGate(string write, string contendedTable)
        {
            _write = write;
            _contendedTable = contendedTable;
        }

        public void Arm() => Interlocked.Exchange(ref _armed, 1);
        public Task WaitForWriteAsync() => _writeReached.Task.WaitAsync(TimeSpan.FromSeconds(15));
        public Task WaitForContendingLockAsync() => _lockReached.Task.WaitAsync(TimeSpan.FromSeconds(15));
        public void Release() => _release.TrySetResult();

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains(_write, StringComparison.OrdinalIgnoreCase) &&
                Interlocked.CompareExchange(ref _armed, 0, 1) == 1)
            {
                Interlocked.Exchange(ref _holding, 1);
                _writeReached.TrySetResult();
                await _release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            }
            else if (Volatile.Read(ref _holding) == 1 &&
                     command.CommandText.Contains(_contendedTable, StringComparison.Ordinal) &&
                     command.CommandText.Contains("FOR UPDATE", StringComparison.OrdinalIgnoreCase))
            {
                _lockReached.TrySetResult();
            }

            return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private sealed class AuditFailureInterceptor : DbCommandInterceptor
    {
        private int _armed;

        public void Arm() => Interlocked.Exchange(ref _armed, 1);

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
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
