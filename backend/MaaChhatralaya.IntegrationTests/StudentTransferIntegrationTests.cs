using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Services;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence;
using MaaChhatralaya.Persistence.Contexts;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class StudentTransferIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public StudentTransferIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Transfer_moves_references_and_occupancy_and_preserves_identity_and_history(
        bool crossBranch)
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        var destination = await AddDestinationAsync(crossBranch);
        var tenantId = _fixture.Data.TenantA.TenantId;
        await using var verify = _fixture.CreateDbContextForTenant(tenantId);
        var before = await verify.Students.AsNoTracking().SingleAsync();
        var sourceBefore = await verify.BedAllocations.AsNoTracking()
            .SingleAsync(item => item.AllocationId == source.AllocationId);

        await TransferAsync(before.StudentId, destination.BedId, tenantId);

        var student = await verify.Students.AsNoTracking().SingleAsync();
        Assert.Equal(destination.BedId, student.BedId);
        Assert.Equal(destination.RoomId, student.RoomId);
        var room = await verify.Rooms.AsNoTracking().SingleAsync(
            item => item.RoomId == destination.RoomId);
        Assert.Equal(room.BranchId, student.BranchId);
        Assert.Equal(crossBranch, before.BranchId != student.BranchId);
        Assert.NotEqual(before.RoomId, student.RoomId);
        Assert.Equal(before.StudentCode, student.StudentCode);
        Assert.Equal(before.TenantId, student.TenantId);
        Assert.Equal(before.CreatedAt, student.CreatedAt);
        Assert.Equal(before.StudentId, student.StudentId);

        var allocations = await verify.BedAllocations.AsNoTracking()
            .OrderBy(item => item.AllocationId).ToListAsync();
        Assert.Equal(2, allocations.Count);
        var released = Assert.Single(allocations, item => !item.IsActive);
        var active = Assert.Single(allocations, item => item.IsActive);
        Assert.Equal(source.AllocationId, released.AllocationId);
        Assert.Equal(sourceBefore.AllocatedDate, released.AllocatedDate);
        Assert.Equal(sourceBefore.CreatedAt, released.CreatedAt);
        Assert.Equal(source.BedId, released.BedId);
        Assert.NotNull(released.ReleasedDate);
        Assert.Equal(released.ReleasedDate, active.AllocatedDate);
        Assert.Equal(active.AllocatedDate, active.CreatedAt);
        Assert.Equal(destination.BedId, active.BedId);
        Assert.Equal(before.StudentId, active.StudentId);
        Assert.Equal(tenantId, active.TenantId);
        Assert.Null(active.ReleasedDate);
        Assert.False((await verify.Beds.AsNoTracking().SingleAsync(
            item => item.BedId == source.BedId)).IsOccupied);
        Assert.True((await verify.Beds.AsNoTracking().SingleAsync(
            item => item.BedId == destination.BedId)).IsOccupied);
        var audit = await verify.AuditLogs.SingleAsync();
        Assert.Equal("Transfer", audit.ActionName);
        Assert.Equal(before.StudentId, audit.EntityId);
        Assert.Equal(tenantId, audit.TenantId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Transfer_rejects_occupied_destination_or_active_allocation(
        bool allocationOnly)
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        var destination = await AddDestinationAsync(false);
        var tenantId = _fixture.Data.TenantA.TenantId;
        await using (var setup = _fixture.CreateDbContextForTenant(tenantId))
        {
            if (allocationOnly)
            {
                var otherStudent = new Student
                {
                    TenantId = tenantId,
                    StudentCode = "SEED-STU-000002",
                    FullName = "Destination Occupant",
                    BranchId = _fixture.Data.StudentA.BranchId,
                    RoomId = destination.RoomId,
                    BedId = destination.BedId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                setup.Students.Add(otherStudent);
                await setup.SaveChangesAsync();
                setup.BedAllocations.Add(new BedAllocation
                {
                    TenantId = tenantId,
                    StudentId = otherStudent.StudentId,
                    BedId = destination.BedId,
                    IsActive = true,
                    AllocatedDate = DateTime.UtcNow
                });
            }
            else
            {
                (await setup.Beds.SingleAsync(
                    item => item.BedId == destination.BedId)).IsOccupied = true;
            }
            await setup.SaveChangesAsync();
        }

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            TransferAsync(source.StudentId, destination.BedId, tenantId));

        Assert.Equal("Destination bed is already occupied.", exception.Message);
        await AssertSourceUnchangedAsync(source, allocationOnly ? 2 : 1);
    }

    [Fact]
    public async Task Transfer_rolls_back_all_writes_when_audit_fails()
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        var destination = await AddDestinationAsync(true);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            TransferAsync(source.StudentId, destination.BedId,
                _fixture.Data.TenantA.TenantId, failAudit: true));

        Assert.Equal("Injected transfer audit failure.", exception.Message);
        await AssertSourceUnchangedAsync(source, 1);
        await using var verify = _fixture.CreateDbContext();
        Assert.False((await verify.Beds.SingleAsync(
            item => item.BedId == destination.BedId)).IsOccupied);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Transfer_rejects_foreign_student_or_destination(bool foreignStudent)
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        var studentId = foreignStudent
            ? _fixture.Data.StudentB.StudentId
            : source.StudentId;
        var bedId = foreignStudent
            ? _fixture.Data.AvailableBedA.BedId
            : _fixture.Data.BedB.BedId;

        await Assert.ThrowsAsync<NotFoundException>(() =>
            TransferAsync(studentId, bedId, _fixture.Data.TenantA.TenantId));

        await AssertSourceUnchangedAsync(source, 1);
        await using var foreign = _fixture.CreateDbContextForTenant(
            _fixture.Data.TenantB.TenantId);
        var student = await foreign.Students.SingleAsync();
        Assert.Equal(_fixture.Data.StudentB.BedId, student.BedId);
        Assert.Empty(await foreign.BedAllocations.ToListAsync());
    }

    [Fact]
    public async Task Transfer_rejects_multiple_source_allocations()
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        // Legacy corruption the indexes now prevent: seed it to keep exercising the defensive check.
        await _fixture.AllowDuplicateActiveAllocationsAsync();
        await using (var setup = _fixture.CreateDbContext())
        {
            setup.BedAllocations.Add(new BedAllocation
            {
                TenantId = source.TenantId,
                StudentId = source.StudentId,
                BedId = _fixture.Data.AvailableBedA.BedId,
                IsActive = true,
                AllocatedDate = DateTime.UtcNow
            });
            await setup.SaveChangesAsync();
        }

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            TransferAsync(source.StudentId, _fixture.Data.AvailableBedA.BedId,
                source.TenantId));

        await AssertSourceUnchangedAsync(source, 2);
    }

    [Fact]
    public async Task Competing_transfers_of_the_same_student_do_not_duplicate_allocations()
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        var destination = await AddDestinationAsync(true);

        var results = await Task.WhenAll(
            Record.ExceptionAsync(() => TransferAsync(
                source.StudentId, destination.BedId, source.TenantId)),
            Record.ExceptionAsync(() => TransferAsync(
                source.StudentId, destination.BedId, source.TenantId)));

        Assert.Single(results, result => result is null);
        Assert.IsType<BusinessRuleException>(
            Assert.Single(results, result => result is not null));
        await using var verify = _fixture.CreateDbContext();
        var allocations = await verify.BedAllocations.ToListAsync();
        Assert.Equal(2, allocations.Count);
        Assert.Equal(destination.BedId,
            Assert.Single(allocations, item => item.IsActive).BedId);
        Assert.Equal(destination.BedId,
            (await verify.Students.SingleAsync()).BedId);
        Assert.False((await verify.Beds.SingleAsync(
            item => item.BedId == source.BedId)).IsOccupied);
        Assert.True((await verify.Beds.SingleAsync(
            item => item.BedId == destination.BedId)).IsOccupied);

        Assert.Single(await verify.AuditLogs.ToListAsync());
    }

    [Theory]
    [InlineData("bed")]
    [InlineData("room")]
    [InlineData("branch")]
    public async Task Transfer_rejects_inactive_destination_hierarchy(string inactiveEntity)
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        var destination = await AddDestinationAsync(true);
        await using (var setup = _fixture.CreateDbContext())
        {
            var room = await setup.Rooms.SingleAsync(
                item => item.RoomId == destination.RoomId);
            if (inactiveEntity == "bed")
            {
                (await setup.Beds.SingleAsync(
                    item => item.BedId == destination.BedId)).IsActive = false;
            }
            else if (inactiveEntity == "room")
            {
                room.IsActive = false;
            }
            else
            {
                (await setup.Branches.SingleAsync(
                    item => item.BranchId == room.BranchId)).IsActive = false;
            }
            await setup.SaveChangesAsync();
        }

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            TransferAsync(source.StudentId, destination.BedId, source.TenantId));

        Assert.Equal("Destination branch, room and bed must be active.", exception.Message);
        await AssertSourceUnchangedAsync(source, 1);
    }

    [Theory]
    [InlineData("admin-a", false)]
    [InlineData("admin-a", true)]
    [InlineData("superadmin-a", true)]
    [InlineData("warden-a", true)]
    public async Task Transfer_api_returns_committed_placement_and_unchanged_student_code(
        string username, bool crossBranch)
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        var destination = await AddDestinationAsync(crossBranch);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users[username]);

        var response = await client.PostAsJsonAsync(
            $"/api/students/{source.StudentId}/transfer",
            new { destinationBedId = destination.BedId });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("success").GetBoolean());
        Assert.Equal("Student transferred successfully.",
            body.GetProperty("message").GetString());
        var data = body.GetProperty("data");
        var before = _fixture.Data.StudentA;
        Assert.Equal(before.StudentCode, data.GetProperty("studentCode").GetString());
        Assert.Equal(before.BranchId, data.GetProperty("oldBranchId").GetInt64());
        Assert.Equal(before.RoomId, data.GetProperty("oldRoomId").GetInt64());
        Assert.Equal(before.BedId, data.GetProperty("oldBedId").GetInt64());
        Assert.Equal(destination.BedId, data.GetProperty("newBedId").GetInt64());
        Assert.Equal(destination.RoomId, data.GetProperty("newRoomId").GetInt64());

        await using var verify = _fixture.CreateDbContext();
        var student = await verify.Students.SingleAsync();
        Assert.Equal(student.BranchId, data.GetProperty("newBranchId").GetInt64());
        Assert.Equal(crossBranch, student.BranchId != before.BranchId);
        Assert.Equal(destination.RoomId, student.RoomId);
        Assert.Equal(destination.BedId, student.BedId);
        Assert.Equal(before.StudentCode, student.StudentCode);
        Assert.Equal(before.TenantId, student.TenantId);
        var allocations = await verify.BedAllocations.ToListAsync();
        Assert.Equal(2, allocations.Count);
        Assert.Equal(source.AllocationId,
            Assert.Single(allocations, item => !item.IsActive).AllocationId);
        Assert.Equal(destination.BedId,
            Assert.Single(allocations, item => item.IsActive).BedId);
        Assert.False((await verify.Beds.SingleAsync(
            item => item.BedId == source.BedId)).IsOccupied);
        Assert.True((await verify.Beds.SingleAsync(
            item => item.BedId == destination.BedId)).IsOccupied);

        var historyResponse = await client.GetAsync(
            $"/api/students/{source.StudentId}/allocation-history");
        if (username != "warden-a")
        {
            Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
            var history = (await historyResponse.Content
                .ReadFromJsonAsync<JsonElement>()).GetProperty("data");
            Assert.Equal(before.StudentCode, history.GetProperty("studentCode").GetString());
            var entries = history.GetProperty("allocations").EnumerateArray().ToList();
            Assert.Equal(2, entries.Count);
            Assert.Equal(source.AllocationId, entries[0].GetProperty("allocationId").GetInt64());
            Assert.False(entries[0].GetProperty("isActive").GetBoolean());
            Assert.Equal(destination.BedId, entries[1].GetProperty("bedId").GetInt64());
            Assert.True(entries[1].GetProperty("isActive").GetBoolean());
        }
        else
        {
            Assert.Equal(HttpStatusCode.Forbidden, historyResponse.StatusCode);
        }
    }

    [Fact]
    public async Task Transfer_api_rejects_occupied_destination_without_changes()
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        var destination = await AddDestinationAsync(true);
        await using (var setup = _fixture.CreateDbContext())
        {
            (await setup.Beds.SingleAsync(
                item => item.BedId == destination.BedId)).IsOccupied = true;
            await setup.SaveChangesAsync();
        }
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync(
            $"/api/students/{source.StudentId}/transfer",
            new { destinationBedId = destination.BedId });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("BUSINESS_RULE", error.GetProperty("ErrorCode").GetString());
        Assert.Equal("Destination bed is already occupied.",
            error.GetProperty("Message").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("TraceId").GetString()));
        await AssertSourceUnchangedAsync(source, 1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Transfer_api_rejects_foreign_student_or_destination(bool foreignStudent)
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        var studentId = foreignStudent ? _fixture.Data.StudentB.StudentId : source.StudentId;
        var bedId = foreignStudent
            ? _fixture.Data.AvailableBedA.BedId
            : _fixture.Data.BedB.BedId;

        var response = await client.PostAsJsonAsync(
            $"/api/students/{studentId}/transfer", new { destinationBedId = bedId });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertSourceUnchangedAsync(source, 1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Transfer_api_requires_positive_destination_bed_id(int? bedId)
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        object request = bedId is null ? new { } : new { destinationBedId = bedId };

        var response = await client.PostAsJsonAsync(
            $"/api/students/{source.StudentId}/transfer", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertSourceUnchangedAsync(source, 1);
    }

    [Fact]
    public async Task Transfer_api_requires_positive_student_id()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync(
            "/api/students/0/transfer",
            new { destinationBedId = _fixture.Data.AvailableBedA.BedId });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("accountant-a")]
    [InlineData("student-a")]
    [InlineData(null)]
    public async Task Transfer_api_requires_authentication_and_permitted_role(string? username)
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = username is null
            ? factory.CreateClient()
            : await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);

        var response = await client.PostAsJsonAsync(
            $"/api/students/{source.StudentId}/transfer",
            new { destinationBedId = _fixture.Data.AvailableBedA.BedId });

        Assert.Equal(username is null ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden,
            response.StatusCode);
        await AssertSourceUnchangedAsync(source, 1);
    }

    [Theory]
    [InlineData("admin-a")]
    [InlineData("superadmin-a")]
    public async Task Allocation_history_returns_chronological_active_and_released_records(
        string username)
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        var earlier = new DateTime(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);
        var historical = new[]
        {
            new BedAllocation
            {
                TenantId = source.TenantId,
                StudentId = source.StudentId,
                BedId = source.BedId,
                AllocatedDate = earlier,
                ReleasedDate = earlier.AddHours(1),
                IsActive = false
            },
            new BedAllocation
            {
                TenantId = source.TenantId,
                StudentId = source.StudentId,
                BedId = source.BedId,
                AllocatedDate = earlier,
                ReleasedDate = earlier.AddHours(2),
                IsActive = false
            }
        };
        await using (var setup = _fixture.CreateDbContext())
        {
            setup.BedAllocations.AddRange(historical);
            await setup.SaveChangesAsync();
            var otherStudent = new Student
            {
                TenantId = source.TenantId,
                StudentCode = "SEED-STU-000002",
                FullName = "Other History Student",
                BranchId = _fixture.Data.StudentA.BranchId,
                RoomId = _fixture.Data.StudentA.RoomId,
                BedId = source.BedId,
                IsActive = true,
                CreatedAt = earlier
            };
            setup.Students.Add(otherStudent);
            await setup.SaveChangesAsync();
            setup.BedAllocations.Add(new BedAllocation
            {
                TenantId = source.TenantId,
                StudentId = otherStudent.StudentId,
                BedId = source.BedId,
                AllocatedDate = earlier,
                ReleasedDate = earlier.AddHours(1),
                IsActive = false
            });
            await setup.SaveChangesAsync();
        }
        await using (var foreign = _fixture.CreateDbContextForTenant(
                         _fixture.Data.TenantB.TenantId))
        {
            foreign.BedAllocations.Add(new BedAllocation
            {
                TenantId = _fixture.Data.TenantB.TenantId,
                StudentId = _fixture.Data.StudentB.StudentId,
                BedId = _fixture.Data.BedB.BedId,
                AllocatedDate = earlier,
                IsActive = true
            });
            await foreign.SaveChangesAsync();
        }
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users[username]);

        var response = await client.GetAsync(
            $"/api/students/{source.StudentId}/allocation-history");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("success").GetBoolean());
        var data = body.GetProperty("data");
        Assert.Equal(_fixture.Data.StudentA.StudentCode,
            data.GetProperty("studentCode").GetString());
        var entries = data.GetProperty("allocations").EnumerateArray().ToList();
        Assert.Equal(
            new[] { historical[0].AllocationId, historical[1].AllocationId, source.AllocationId },
            entries.Select(item => item.GetProperty("allocationId").GetInt64()));
        Assert.Equal(new[] { false, false, true },
            entries.Select(item => item.GetProperty("isActive").GetBoolean()));
        Assert.Equal(earlier, entries[0].GetProperty("allocatedDate").GetDateTime());
        Assert.Equal(earlier.AddHours(1), entries[0].GetProperty("releasedDate").GetDateTime());
        Assert.Equal(JsonValueKind.Null, entries[2].GetProperty("releasedDate").ValueKind);

        await using var verify = _fixture.CreateDbContext();
        var bed = await verify.Beds.SingleAsync(item => item.BedId == source.BedId);
        var room = await verify.Rooms.SingleAsync(item => item.RoomId == bed.RoomId);
        var branch = await verify.Branches.SingleAsync(item => item.BranchId == room.BranchId);
        Assert.All(entries, entry =>
        {
            Assert.Equal(bed.BedId, entry.GetProperty("bedId").GetInt64());
            Assert.Equal(bed.BedNumber, entry.GetProperty("bedNumber").GetString());
            Assert.Equal(room.RoomId, entry.GetProperty("roomId").GetInt64());
            Assert.Equal(room.RoomNumber, entry.GetProperty("roomNumber").GetString());
            Assert.Equal(branch.BranchId, entry.GetProperty("branchId").GetInt64());
            Assert.Equal(branch.BranchName, entry.GetProperty("branchName").GetString());
        });
        Assert.Equal(4, await verify.BedAllocations.CountAsync());
        var active = await verify.BedAllocations.SingleAsync(item => item.IsActive);
        Assert.Equal(source.AllocationId, active.AllocationId);
        Assert.Null(active.ReleasedDate);
        Assert.True(bed.IsOccupied);
        Assert.Empty(await verify.AuditLogs.ToListAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Allocation_history_returns_identical_not_found_for_foreign_or_missing_student(
        bool foreignStudent)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        var studentId = foreignStudent ? _fixture.Data.StudentB.StudentId : long.MaxValue;

        var response = await client.GetAsync(
            $"/api/students/{studentId}/allocation-history");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("NOT_FOUND", error.GetProperty("ErrorCode").GetString());
        Assert.Equal("Student not found.", error.GetProperty("Message").GetString());
    }

    [Fact]
    public async Task Allocation_history_returns_empty_array_for_student_without_allocations()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.GetAsync(
            $"/api/students/{_fixture.Data.StudentA.StudentId}/allocation-history");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal(_fixture.Data.StudentA.StudentCode, data.GetProperty("studentCode").GetString());
        Assert.Empty(data.GetProperty("allocations").EnumerateArray());
    }

    [Theory]
    [InlineData("inactive")]
    [InlineData("missing-room")]
    [InlineData("foreign-bed")]
    public async Task Allocation_history_keeps_records_without_exposing_unavailable_references(
        string referenceState)
    {
        await _fixture.ResetAndSeedAsync();
        var source = await AddSourceAllocationAsync();
        await using (var setup = _fixture.CreateDbContext())
        {
            var bed = await setup.Beds.SingleAsync(item => item.BedId == source.BedId);
            var room = await setup.Rooms.SingleAsync(item => item.RoomId == bed.RoomId);
            if (referenceState == "inactive")
            {
                bed.IsActive = false;
                room.IsActive = false;
                (await setup.Branches.SingleAsync(
                    item => item.BranchId == room.BranchId)).IsActive = false;
            }
            else if (referenceState == "missing-room")
            {
                bed.RoomId = long.MaxValue;
            }
            else
            {
                (await setup.BedAllocations.SingleAsync()).BedId = _fixture.Data.BedB.BedId;
            }
            await setup.SaveChangesAsync();
        }
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.GetAsync(
            $"/api/students/{source.StudentId}/allocation-history");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var entry = Assert.Single((await response.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("allocations").EnumerateArray());
        Assert.Equal(source.AllocationId, entry.GetProperty("allocationId").GetInt64());
        if (referenceState == "inactive")
        {
            Assert.Equal(_fixture.Data.OccupiedBedA.BedNumber,
                entry.GetProperty("bedNumber").GetString());
            Assert.Equal(_fixture.Data.StudentA.RoomId, entry.GetProperty("roomId").GetInt64());
            Assert.Equal(_fixture.Data.StudentA.BranchId, entry.GetProperty("branchId").GetInt64());
        }
        else
        {
            Assert.Equal(JsonValueKind.Null, entry.GetProperty("roomId").ValueKind);
            Assert.Equal(JsonValueKind.Null, entry.GetProperty("roomNumber").ValueKind);
            Assert.Equal(JsonValueKind.Null, entry.GetProperty("branchId").ValueKind);
            Assert.Equal(JsonValueKind.Null, entry.GetProperty("branchName").ValueKind);
            Assert.Equal(referenceState == "foreign-bed" ? null : _fixture.Data.OccupiedBedA.BedNumber,
                entry.GetProperty("bedNumber").GetString());
        }
    }

    [Theory]
    [InlineData("warden-a")]
    [InlineData("accountant-a")]
    [InlineData("student-a")]
    [InlineData(null)]
    public async Task Allocation_history_requires_owner_role_and_authentication(string? username)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = username is null ? factory.CreateClient() :
            await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);

        var response = await client.GetAsync(
            $"/api/students/{_fixture.Data.StudentA.StudentId}/allocation-history");

        Assert.Equal(username is null ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Allocation_history_requires_positive_student_id()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.GetAsync("/api/students/0/allocation-history");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<BedAllocation> AddSourceAllocationAsync()
    {
        await using var context = _fixture.CreateDbContext();
        var allocation = new BedAllocation
        {
            TenantId = _fixture.Data.TenantA.TenantId,
            StudentId = _fixture.Data.StudentA.StudentId,
            BedId = _fixture.Data.OccupiedBedA.BedId,
            AllocatedDate = DateTime.UtcNow.AddDays(-1),
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            IsActive = true
        };
        context.BedAllocations.Add(allocation);
        await context.SaveChangesAsync();
        return allocation;
    }

    private async Task<Bed> AddDestinationAsync(bool crossBranch)
    {
        await using var context = _fixture.CreateDbContext();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var branchId = _fixture.Data.StudentA.BranchId;
        if (crossBranch)
        {
            var branch = new Branch
            {
                TenantId = tenantId,
                BranchCode = "TRANSFER",
                BranchName = "Transfer Branch",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Branches.Add(branch);
            await context.SaveChangesAsync();
            branchId = branch.BranchId;
        }
        var room = new Room
        {
            TenantId = tenantId,
            BranchId = branchId,
            RoomNumber = "TRANSFER-101",
            Capacity = 2,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Rooms.Add(room);
        await context.SaveChangesAsync();
        var bed = new Bed
        {
            TenantId = tenantId,
            RoomId = room.RoomId,
            BedNumber = "TRANSFER-1",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Beds.Add(bed);
        await context.SaveChangesAsync();
        return bed;
    }

    private async Task TransferAsync(
        long studentId, long destinationBedId, long tenantId, bool failAudit = false)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var currentUser = new TestCurrentUser(
            tenantId, _fixture.Data.Users["admin-a"].UserId);
        IAuditLogService audit = new AuditLogService(
            new AuditLogRepository(context), currentUser);
        if (failAudit)
        {
            audit = new FailingAuditService(audit);
        }
        var service = new StudentTransferService(
            new StudentRepository(context),
            new BedAllocationRepository(context),
            new BedRepository(context),
            new RoomRepository(context),
            new BranchRepository(context),
            currentUser,
            audit,
            new UnitOfWork(context, new TenantContext(tenantId)));
        await service.TransferAsync(studentId, destinationBedId);
    }

    private async Task AssertSourceUnchangedAsync(BedAllocation source, int allocationCount)
    {
        await using var verify = _fixture.CreateDbContext();
        var student = await verify.Students.SingleAsync(
            item => item.StudentId == source.StudentId);
        Assert.Equal(_fixture.Data.StudentA.BranchId, student.BranchId);
        Assert.Equal(_fixture.Data.StudentA.RoomId, student.RoomId);
        Assert.Equal(source.BedId, student.BedId);
        Assert.Equal(_fixture.Data.StudentA.StudentCode, student.StudentCode);
        Assert.Equal(source.TenantId, student.TenantId);
        var allocation = await verify.BedAllocations.SingleAsync(
            item => item.AllocationId == source.AllocationId);
        Assert.True(allocation.IsActive);
        Assert.Null(allocation.ReleasedDate);
        Assert.Equal(allocationCount, await verify.BedAllocations.CountAsync());
        Assert.True((await verify.Beds.SingleAsync(
            item => item.BedId == source.BedId)).IsOccupied);
        Assert.Empty(await verify.AuditLogs.ToListAsync());
    }

    private sealed class TenantContext(long tenantId) : ITenantExecutionContext
    {
        public long TenantId => tenantId;
    }

    private sealed class TestCurrentUser(long tenantId, long userId) : ICurrentUserService
    {
        public long TenantId => tenantId;
        public long UserId => userId;
        public long RoleId => 1;
        public long SessionId => 1;
        public string Username => "student-transfer-test";
    }

    private sealed class FailingAuditService(IAuditLogService inner) : IAuditLogService
    {
        public async Task LogAsync(
            string moduleName, string actionName, string entityName,
            long entityId, string description)
        {
            await inner.LogAsync(moduleName, actionName, entityName, entityId, description);
            throw new InvalidOperationException("Injected transfer audit failure.");
        }

        public Task LogForUserAsync(
            long userId, long tenantId, string moduleName, string actionName,
            string entityName, long entityId, string description) =>
            inner.LogForUserAsync(
                userId, tenantId, moduleName, actionName, entityName, entityId, description);

        public Task<List<AuditLog>> GetRecentAsync() => inner.GetRecentAsync();
    }
}
