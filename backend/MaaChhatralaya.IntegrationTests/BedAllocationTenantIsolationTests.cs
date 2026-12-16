using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class BedAllocationTenantIsolationTests
{
    private readonly PostgresFixture _fixture;

    public BedAllocationTenantIsolationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Tenant_cannot_allocate_using_foreign_student_or_bed()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var foreignStudentResponse = await client.PostAsync(
            $"/api/BedAllocation/allocate?studentId={_fixture.Data.StudentB.StudentId}&bedId={_fixture.Data.AvailableBedA.BedId}",
            content: null);
        var foreignBedResponse = await client.PostAsync(
            $"/api/BedAllocation/allocate?studentId={_fixture.Data.StudentA.StudentId}&bedId={_fixture.Data.BedB.BedId}",
            content: null);

        Assert.Equal(HttpStatusCode.NotFound, foreignStudentResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignBedResponse.StatusCode);

        await using var context = _fixture.CreateDbContext();
        Assert.Empty(await context.BedAllocations.ToListAsync());
        Assert.False(await context.Beds
            .Where(bed => bed.BedId == _fixture.Data.AvailableBedA.BedId)
            .Select(bed => bed.IsOccupied)
            .SingleAsync());
    }

    [Fact]
    public async Task Allocate_and_checkout_update_tenant_bed_state()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var allocationResponse = await client.PostAsync(
            $"/api/BedAllocation/allocate?studentId={_fixture.Data.StudentA.StudentId}&bedId={_fixture.Data.AvailableBedA.BedId}",
            content: null);
        Assert.Equal(HttpStatusCode.OK, allocationResponse.StatusCode);

        var checkoutResponse = await client.PostAsync(
            $"/api/BedAllocation/checkout?studentId={_fixture.Data.StudentA.StudentId}",
            content: null);
        Assert.Equal(HttpStatusCode.OK, checkoutResponse.StatusCode);

        await using var context = _fixture.CreateDbContext();
        var allocation = await context.BedAllocations.SingleAsync();
        var bed = await context.Beds.SingleAsync(
            item => item.BedId == _fixture.Data.AvailableBedA.BedId);

        Assert.False(allocation.IsActive);
        Assert.NotNull(allocation.ReleasedDate);
        Assert.False(bed.IsOccupied);
        Assert.Equal(_fixture.Data.TenantA.TenantId, allocation.TenantId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Allocation_requires_an_active_student(bool isActive)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        var studentId = _fixture.Data.StudentA.StudentId;
        var bedId = _fixture.Data.AvailableBedA.BedId;

        if (!isActive)
        {
            var deactivated = await client.PatchAsync(
                $"/api/Student/{studentId}/deactivate", null);
            Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        }

        var response = await client.PostAsync(
            $"/api/BedAllocation/allocate?studentId={studentId}&bedId={bedId}",
            content: null);

        Assert.Equal(isActive ? HttpStatusCode.OK : HttpStatusCode.Conflict,
            response.StatusCode);
        if (!isActive)
        {
            var error = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("BUSINESS_RULE", error.GetProperty("ErrorCode").GetString());
            Assert.Equal("Student is inactive.", error.GetProperty("Message").GetString());
        }

        await using var context = _fixture.CreateDbContext();
        var allocations = await context.BedAllocations.ToListAsync();
        if (isActive)
        {
            var allocation = Assert.Single(allocations);
            Assert.Equal(studentId, allocation.StudentId);
            Assert.Equal(bedId, allocation.BedId);
            Assert.Equal(_fixture.Data.TenantA.TenantId, allocation.TenantId);
            Assert.True(allocation.IsActive);
        }
        else
        {
            Assert.Empty(allocations);
        }

        Assert.Equal(isActive, (await context.Beds.SingleAsync(
            bed => bed.BedId == bedId)).IsOccupied);
        Assert.Equal(isActive ? 1 : 0, await context.AuditLogs.CountAsync(
            log => log.ModuleName == "BedAllocation" && log.ActionName == "Allocate"));
    }

    [Fact]
    public async Task Student_with_active_allocation_cannot_be_deactivated()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var studentId = _fixture.Data.StudentA.StudentId;
        var bedId = _fixture.Data.AvailableBedA.BedId;
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync(
            $"/api/BedAllocation/allocate?studentId={studentId}&bedId={bedId}", null)).StatusCode);

        var response = await client.PatchAsync($"/api/Student/{studentId}/deactivate", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("BUSINESS_RULE", error.GetProperty("ErrorCode").GetString());
        Assert.Equal("Student must be checked out before deactivation.",
            error.GetProperty("Message").GetString());
        await using var verify = _fixture.CreateDbContext();
        Assert.True((await verify.Students.SingleAsync()).IsActive);
        Assert.True((await verify.BedAllocations.SingleAsync()).IsActive);
        Assert.True((await verify.Beds.SingleAsync(bed => bed.BedId == bedId)).IsOccupied);
        Assert.False(await verify.AuditLogs.AnyAsync(log =>
            log.ModuleName == "Student" && log.ActionName == "Deactivate"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Student_without_active_allocation_can_be_deactivated(bool afterCheckout)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var studentId = _fixture.Data.StudentA.StudentId;
        var bedId = _fixture.Data.AvailableBedA.BedId;
        if (afterCheckout)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsync(
                $"/api/BedAllocation/allocate?studentId={studentId}&bedId={bedId}", null)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsync(
                $"/api/BedAllocation/checkout?studentId={studentId}", null)).StatusCode);
        }

        var response = await client.PatchAsync($"/api/Student/{studentId}/deactivate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var verify = _fixture.CreateDbContext();
        var student = await verify.Students.SingleAsync();
        Assert.False(student.IsActive);
        Assert.Equal(_fixture.Data.StudentA.StudentCode, student.StudentCode);
        Assert.Equal(_fixture.Data.StudentA.BranchId, student.BranchId);
        Assert.Equal(_fixture.Data.StudentA.RoomId, student.RoomId);
        Assert.Equal(_fixture.Data.StudentA.BedId, student.BedId);
        Assert.False((await verify.Beds.SingleAsync(bed => bed.BedId == bedId)).IsOccupied);
        var allocations = await verify.BedAllocations.ToListAsync();
        if (afterCheckout)
        {
            var allocation = Assert.Single(allocations);
            Assert.False(allocation.IsActive);
            Assert.NotNull(allocation.ReleasedDate);
        }
        else
        {
            Assert.Empty(allocations);
        }
        Assert.True(await verify.AuditLogs.AnyAsync(log =>
            log.ModuleName == "Student" && log.ActionName == "Deactivate" &&
            log.EntityId == studentId && log.TenantId == _fixture.Data.TenantA.TenantId));
    }

    [Fact]
    public async Task Student_deactivation_remains_tenant_scoped()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        var response = await client.PatchAsync(
            $"/api/Student/{_fixture.Data.StudentB.StudentId}/deactivate", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var foreign = _fixture.CreateDbContextForTenant(_fixture.Data.TenantB.TenantId);
        Assert.True((await foreign.Students.SingleAsync()).IsActive);
        Assert.False(await foreign.AuditLogs.AnyAsync(log =>
            log.ModuleName == "Student" && log.ActionName == "Deactivate"));
    }

    [Fact]
    public async Task Reactivation_preserves_student_placement_and_released_allocation()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var studentId = _fixture.Data.StudentA.StudentId;
        var bedId = _fixture.Data.AvailableBedA.BedId;

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync(
            $"/api/BedAllocation/allocate?studentId={studentId}&bedId={bedId}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync(
            $"/api/BedAllocation/checkout?studentId={studentId}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PatchAsync(
            $"/api/Student/{studentId}/deactivate", null)).StatusCode);

        await using var before = _fixture.CreateDbContext();
        var original = await before.Students.AsNoTracking().SingleAsync();
        var released = await before.BedAllocations.AsNoTracking().SingleAsync();

        var response = await client.PatchAsync($"/api/Student/{studentId}/reactivate", null);
        var repeated = await client.PatchAsync($"/api/Student/{studentId}/reactivate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        await using var verify = _fixture.CreateDbContext();
        var student = await verify.Students.SingleAsync();
        Assert.True(student.IsActive);
        Assert.Equal(original.StudentCode, student.StudentCode);
        Assert.Equal(original.BranchId, student.BranchId);
        Assert.Equal(original.RoomId, student.RoomId);
        Assert.Equal(original.BedId, student.BedId);
        var allocation = Assert.Single(await verify.BedAllocations.ToListAsync());
        Assert.Equal(released.AllocationId, allocation.AllocationId);
        Assert.Equal(released.ReleasedDate, allocation.ReleasedDate);
        Assert.False(allocation.IsActive);
        Assert.False((await verify.Beds.SingleAsync(bed => bed.BedId == bedId)).IsOccupied);
        var audit = Assert.Single(await verify.AuditLogs.Where(log =>
            log.ModuleName == "Student" && log.ActionName == "Reactivate").ToListAsync());
        Assert.Equal(studentId, audit.EntityId);
        Assert.Equal(_fixture.Data.TenantA.TenantId, audit.TenantId);
        Assert.Equal(_fixture.Data.Users["admin-a"].UserId, audit.UserId);
    }

    [Fact]
    public async Task Reactivating_active_student_is_a_no_op()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        var studentId = _fixture.Data.StudentA.StudentId;

        var response = await client.PatchAsync($"/api/Student/{studentId}/reactivate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.True((await verify.Students.SingleAsync()).IsActive);
        Assert.Empty(await verify.BedAllocations.ToListAsync());
        Assert.False(await verify.AuditLogs.AnyAsync(log =>
            log.ModuleName == "Student" && log.ActionName == "Reactivate"));
    }

    [Fact]
    public async Task Student_reactivation_remains_tenant_scoped()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var foreign = _fixture.CreateDbContextForTenant(_fixture.Data.TenantB.TenantId))
        {
            var student = await foreign.Students.SingleAsync();
            student.IsActive = false;
            await foreign.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        var response = await client.PatchAsync(
            $"/api/Student/{_fixture.Data.StudentB.StudentId}/reactivate", null);
        var missing = await client.PatchAsync("/api/Student/999999999/reactivate", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        await using var verify = _fixture.CreateDbContextForTenant(_fixture.Data.TenantB.TenantId);
        Assert.False((await verify.Students.SingleAsync()).IsActive);
        Assert.False(await verify.AuditLogs.AnyAsync(log =>
            log.ModuleName == "Student" && log.ActionName == "Reactivate"));
    }

    [Fact]
    public async Task Concurrent_reactivation_records_only_one_audit()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            var student = await context.Students.SingleAsync();
            student.IsActive = false;
            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var studentId = _fixture.Data.StudentA.StudentId;
        var responses = await Task.WhenAll(
            client.PatchAsync($"/api/Student/{studentId}/reactivate", null),
            client.PatchAsync($"/api/Student/{studentId}/reactivate", null));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        await using var verify = _fixture.CreateDbContext();
        Assert.True((await verify.Students.SingleAsync()).IsActive);
        Assert.Equal(1, await verify.AuditLogs.CountAsync(log =>
            log.ModuleName == "Student" && log.ActionName == "Reactivate"));
    }
}
