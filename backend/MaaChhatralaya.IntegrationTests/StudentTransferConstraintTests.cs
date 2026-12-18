using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// A transfer whose checks pass but whose allocation insert still hits an active-allocation unique
/// index (a competing writer that bypassed the row locks) must return 409 and roll everything back,
/// like allocation does. The competing row is committed just before the transfer's insert runs.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class StudentTransferConstraintTests(PostgresFixture fixture)
{
    private const long ForeignStudentId = 987_654;

    [Fact]
    public async Task A_late_active_bed_conflict_returns_409_and_rolls_the_transfer_back()
    {
        await fixture.ResetAndSeedAsync();
        var tenantId = fixture.Data.TenantA.TenantId;
        var source = await AddSourceAllocationAsync();
        var destination = await AddDestinationAsync();
        var competing = (Student: ForeignStudentId, Bed: destination.BedId);
        var injector = new CompetingWriter(fixture.ConnectionString, tenantId, competing.Student, competing.Bed);
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var configured = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<HostelDbContext>();
                services.RemoveAll<DbContextOptions<HostelDbContext>>();
                services.AddDbContext<HostelDbContext>(options => options
                    .UseNpgsql(fixture.ConnectionString)
                    .AddInterceptors(injector));
            }));
        using var client = configured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            await TestJwtTokenFactory.CreateAccessTokenAsync(configured.Services, fixture.Data.Users["admin-a"]));

        var response = await client.PostAsJsonAsync(
            $"/api/students/{source.StudentId}/transfer", new { destinationBedId = destination.BedId });

        Assert.True(injector.Injected);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("BUSINESS_RULE", error.GetProperty("ErrorCode").GetString());
        Assert.Equal("Bed is already occupied.", error.GetProperty("Message").GetString());

        await using var verify = fixture.CreateDbContext();
        var student = await verify.Students.SingleAsync(item => item.StudentId == source.StudentId);
        Assert.Equal(fixture.Data.StudentA.BranchId, student.BranchId);
        Assert.Equal(fixture.Data.StudentA.RoomId, student.RoomId);
        Assert.Equal(source.BedId, student.BedId);
        var allocations = await verify.BedAllocations.IgnoreQueryFilters().OrderBy(item => item.AllocationId).ToListAsync();
        Assert.Equal(2, allocations.Count);
        var original = Assert.Single(allocations, item => item.AllocationId == source.AllocationId);
        Assert.True(original.IsActive);
        Assert.Null(original.ReleasedDate);
        var late = Assert.Single(allocations, item => item.AllocationId != source.AllocationId);
        Assert.Equal((competing.Student, competing.Bed), (late.StudentId, late.BedId));
        Assert.True((await verify.Beds.SingleAsync(item => item.BedId == source.BedId)).IsOccupied);
        Assert.False((await verify.Beds.SingleAsync(item => item.BedId == destination.BedId)).IsOccupied);
        Assert.Empty(await verify.AuditLogs.IgnoreQueryFilters()
            .Where(item => item.ActionName == "Transfer").ToListAsync());
    }

    // A Student-index conflict cannot be injected into the HTTP flow (the source allocation is still
    // active at that point), so both indexes are checked at the repository save the transfer uses.
    [Theory]
    [InlineData("bed", "Bed is already occupied.")]
    [InlineData("student", "Student already has an active bed.")]
    public async Task The_save_the_transfer_uses_maps_both_active_allocation_indexes_to_a_business_conflict(
        string kind, string message)
    {
        await fixture.ResetAndSeedAsync();
        var student = fixture.Data.StudentA;
        await using (var context = fixture.CreateDbContext())
        {
            context.BedAllocations.Add(new BedAllocation
            {
                TenantId = student.TenantId, StudentId = student.StudentId, BedId = 201,
                AllocatedDate = DateTime.UtcNow, IsActive = true
            });
            await context.SaveChangesAsync();
        }

        await using var write = fixture.CreateDbContext();
        var tracked = await write.Students.SingleAsync(item => item.StudentId == student.StudentId);
        write.BedAllocations.Add(new BedAllocation
        {
            TenantId = student.TenantId,
            StudentId = kind == "student" ? student.StudentId : 555,
            BedId = kind == "bed" ? 201 : 202,
            AllocatedDate = DateTime.UtcNow, IsActive = true
        });

        var conflict = await Assert.ThrowsAsync<BusinessRuleException>(
            () => new StudentRepository(write).UpdateAsync(tracked));

        Assert.Equal(message, conflict.Message);
    }

    [Fact]
    public async Task Other_database_errors_are_not_translated()
    {
        await fixture.ResetAndSeedAsync();
        var first = fixture.Data.StudentA;
        await using (var context = fixture.CreateDbContext())
        {
            context.Students.Add(new Student
            {
                TenantId = first.TenantId, StudentCode = "OTHER-STU-002", BranchId = first.BranchId,
                RoomId = first.RoomId, BedId = first.BedId, FullName = "Other student",
                MobileNumber = "9000000077", Email = "other@integration.test", Address = "x",
                IsActive = true, CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        await using var write = fixture.CreateDbContext();
        var other = await write.Students.SingleAsync(item => item.StudentCode == "OTHER-STU-002");
        other.StudentCode = first.StudentCode;

        var failure = await Assert.ThrowsAsync<DbUpdateException>(
            () => new StudentRepository(write).UpdateAsync(other));

        var violation = Assert.IsType<PostgresException>(failure.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, violation.SqlState);
        Assert.NotEqual("UX_BedAllocations_Bed_Active", violation.ConstraintName);
        Assert.NotEqual("UX_BedAllocations_Student_Active", violation.ConstraintName);
    }

    private async Task<BedAllocation> AddSourceAllocationAsync()
    {
        await using var context = fixture.CreateDbContext();
        var allocation = new BedAllocation
        {
            TenantId = fixture.Data.TenantA.TenantId,
            StudentId = fixture.Data.StudentA.StudentId,
            BedId = fixture.Data.OccupiedBedA.BedId,
            AllocatedDate = DateTime.UtcNow.AddDays(-1),
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            IsActive = true
        };
        context.BedAllocations.Add(allocation);
        await context.SaveChangesAsync();
        return allocation;
    }

    private async Task<Bed> AddDestinationAsync()
    {
        await using var context = fixture.CreateDbContext();
        var tenantId = fixture.Data.TenantA.TenantId;
        var room = new Room
        {
            TenantId = tenantId, BranchId = fixture.Data.StudentA.BranchId, RoomNumber = "CONSTRAINT-101",
            Capacity = 2, IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Rooms.Add(room);
        await context.SaveChangesAsync();
        var bed = new Bed
        {
            TenantId = tenantId, RoomId = room.RoomId, BedNumber = "CONSTRAINT-1",
            IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Beds.Add(bed);
        await context.SaveChangesAsync();
        return bed;
    }

    /// <summary>Commits one competing active allocation on a separate connection just before the transfer's insert.</summary>
    private sealed class CompetingWriter(string connectionString, long tenantId, long studentId, long bedId)
        : DbCommandInterceptor
    {
        private int _done;
        public bool Injected => Volatile.Read(ref _done) == 1;

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO \"BedAllocations\"", StringComparison.OrdinalIgnoreCase) &&
                Interlocked.CompareExchange(ref _done, 1, 0) == 0)
            {
                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync(cancellationToken);
                await using var insert = new NpgsqlCommand(
                    """
                    INSERT INTO "BedAllocations" ("TenantId", "StudentId", "BedId", "AllocatedDate", "IsActive", "CreatedAt")
                    VALUES (@tenant, @student, @bed, now(), TRUE, now())
                    """, connection);
                insert.Parameters.AddWithValue("tenant", tenantId);
                insert.Parameters.AddWithValue("student", studentId);
                insert.Parameters.AddWithValue("bed", bedId);
                await insert.ExecuteNonQueryAsync(cancellationToken);
            }
            return result;
        }
    }
}
