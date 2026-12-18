using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class RbacIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public RbacIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Fee_structure_policy_enforces_role_matrix(
        string username,
        HttpStatusCode expectedStatus)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);

        var response = await client.GetAsync("/api/FeeStructure");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Dashboard_requires_financial_reporting_permission(
        string username,
        HttpStatusCode expectedStatus)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);

        var response = await client.GetAsync("/api/Dashboard/summary");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.Forbidden, HttpStatusCode.OK)]
    [InlineData("student-a", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    public async Task Financial_endpoints_enforce_role_matrix(
        string username,
        HttpStatusCode financeStatus,
        HttpStatusCode recoveryReadStatus)
    {
        await _fixture.ResetAndSeedAsync();
        long recoveryCaseId;
        await using (var context = _fixture.CreateDbContext())
        {
            var recoveryCase = new RecoveryCase
            {
                TenantId = _fixture.Data.TenantA.TenantId,
                StudentId = _fixture.Data.StudentA.StudentId,
                PendingAmount = 100m,
                Status = "Pending",
                Notes = "RBAC seed",
                CreatedAt = DateTime.UtcNow,
                CreatedByUserId = _fixture.Data.Users["superadmin-a"].UserId
            };
            context.RecoveryCases.Add(recoveryCase);
            await context.SaveChangesAsync();
            recoveryCaseId = recoveryCase.Id;
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);
        var studentId = _fixture.Data.StudentA.StudentId;

        var assignment = await client.PostAsJsonAsync("/api/FeeAssignment", new
        {
            StudentId = studentId,
            FeeStructureId = _fixture.Data.FeeStructureA.Id,
            BranchId = _fixture.Data.StudentA.BranchId,
            AssignedAmount = 250m,
            DueDate = DateTime.UtcNow.AddDays(30)
        });
        Assert.Equal(financeStatus, assignment.StatusCode);

        var payment = await client.PostAsJsonAsync("/api/FeeCollection/pay", new
        {
            StudentId = studentId,
            Amount = 50m,
            PaymentMode = "Cash",
            Remarks = "RBAC payment"
        });
        Assert.Equal(financeStatus, payment.StatusCode);
        Assert.Equal(financeStatus,
            (await client.GetAsync($"/api/FeeCollection/student/{studentId}")).StatusCode);
        var reportingStatus = username == "accountant-a" ? HttpStatusCode.Forbidden : financeStatus;
        Assert.Equal(reportingStatus,
            (await client.GetAsync($"/api/Finance/student/{studentId}")).StatusCode);

        var createRecovery = await client.PostAsJsonAsync("/api/RecoveryCase", new
        {
            StudentId = studentId,
            PendingAmount = 100m,
            Notes = "RBAC created"
        });
        Assert.Equal(financeStatus, createRecovery.StatusCode);

        var updateRecovery = await client.PutAsJsonAsync(
            $"/api/RecoveryCase/{recoveryCaseId}/status",
            new { Status = "Contacted", Notes = "RBAC updated" });
        Assert.Equal(financeStatus, updateRecovery.StatusCode);
        Assert.Equal(recoveryReadStatus,
            (await client.GetAsync("/api/RecoveryCase")).StatusCode);
        Assert.Equal(recoveryReadStatus,
            (await client.GetAsync("/api/RecoveryCase/dashboard")).StatusCode);

        await using var verifyContext = _fixture.CreateDbContext();
        var allowed = financeStatus == HttpStatusCode.OK;
        Assert.Equal(allowed, await verifyContext.StudentFeeAssignments.AnyAsync(
            item => item.AssignedAmount == 250m && item.StudentId == studentId));
        Assert.Equal(allowed, await verifyContext.FeeTransactions.AnyAsync(
            item => item.Remarks == "RBAC payment" && item.StudentId == studentId));
        Assert.Equal(allowed, await verifyContext.RecoveryCases.AnyAsync(
            item => item.Notes == "RBAC created" && item.StudentId == studentId));
        var updatedCase = await verifyContext.RecoveryCases.SingleAsync(
            item => item.Id == recoveryCaseId);
        Assert.Equal(allowed ? "Contacted" : "Pending", updatedCase.Status);
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Student_reactivation_enforces_role_matrix(
        string username, HttpStatusCode expectedStatus)
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            var student = await context.Students.SingleAsync();
            student.IsActive = false;
            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);
        var response = await client.PatchAsync(
            $"/api/Student/{_fixture.Data.StudentA.StudentId}/reactivate", null);

        Assert.Equal(expectedStatus, response.StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.Equal(expectedStatus == HttpStatusCode.OK, (await verify.Students.SingleAsync()).IsActive);
        Assert.Equal(expectedStatus == HttpStatusCode.OK ? 1 : 0,
            await verify.AuditLogs.CountAsync(log =>
                log.ModuleName == "Student" && log.ActionName == "Reactivate"));
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData("accountant-a", HttpStatusCode.OK, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    public async Task Student_endpoints_enforce_role_matrix(
        string username,
        HttpStatusCode readStatus,
        HttpStatusCode mutationStatus,
        HttpStatusCode deactivateStatus)
    {
        await _fixture.ResetAndSeedAsync();
        // A new admission needs a branch linked to an active hostel.
        await _fixture.LinkBranchToHostelAsync(_fixture.Data.TenantA.TenantId, _fixture.Data.StudentA.BranchId);
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users[username]);
        var student = _fixture.Data.StudentA;
        var foreignStudent = _fixture.Data.StudentB;
        var create = new
        {
            student.BranchId,
            student.RoomId,
            BedId = _fixture.Data.AvailableBedA.BedId,
            FullName = "RBAC created student",
            MobileNumber = "9000000010",
            Email = "rbac-student@integration.test",
            Address = "RBAC address"
        };
        var update = new
        {
            FullName = "RBAC updated student",
            MobileNumber = "9000000011",
            Email = "updated-student@integration.test",
            Address = "Updated RBAC address"
        };

        Assert.Equal(mutationStatus,
            (await client.PostAsJsonAsync("/api/Student", create)).StatusCode);
        Assert.Equal(readStatus,
            (await client.GetAsync("/api/Student")).StatusCode);
        Assert.Equal(readStatus,
            (await client.GetAsync($"/api/Student/{student.StudentId}")).StatusCode);
        Assert.Equal(mutationStatus,
            (await client.PutAsJsonAsync(
                $"/api/Student/{student.StudentId}", update)).StatusCode);
        Assert.Equal(deactivateStatus,
            (await client.PatchAsync(
                $"/api/Student/{student.StudentId}/deactivate", null)).StatusCode);

        if (readStatus == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.GetAsync(
                    $"/api/Student/{foreignStudent.StudentId}")).StatusCode);
        }

        if (mutationStatus == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.PutAsJsonAsync(
                    $"/api/Student/{foreignStudent.StudentId}", update)).StatusCode);
        }

        if (deactivateStatus == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.PatchAsync(
                    $"/api/Student/{foreignStudent.StudentId}/deactivate", null)).StatusCode);
        }

        await using var context = _fixture.CreateDbContext();
        Assert.Equal(mutationStatus == HttpStatusCode.OK,
            await context.Students.AnyAsync(
                item => item.FullName == "RBAC created student"));
        var storedStudent = await context.Students.SingleAsync(
            item => item.StudentId == student.StudentId);
        Assert.Equal(
            mutationStatus == HttpStatusCode.OK ? update.FullName : student.FullName,
            storedStudent.FullName);
        Assert.Equal(
            mutationStatus == HttpStatusCode.OK ? update.MobileNumber : student.MobileNumber,
            storedStudent.MobileNumber);
        Assert.Equal(
            mutationStatus == HttpStatusCode.OK ? update.Email : student.Email,
            storedStudent.Email);
        Assert.Equal(
            mutationStatus == HttpStatusCode.OK ? update.Address : student.Address,
            storedStudent.Address);
        Assert.Equal(deactivateStatus != HttpStatusCode.OK, storedStudent.IsActive);

        var storedForeignStudent = await context.Students
            .IgnoreQueryFilters()
            .SingleAsync(
            item => item.StudentId == foreignStudent.StudentId);
        Assert.Equal(foreignStudent.FullName, storedForeignStudent.FullName);
        Assert.Equal(foreignStudent.MobileNumber, storedForeignStudent.MobileNumber);
        Assert.Equal(foreignStudent.Email, storedForeignStudent.Email);
        Assert.Equal(foreignStudent.Address, storedForeignStudent.Address);
        Assert.Equal(foreignStudent.IsActive, storedForeignStudent.IsActive);
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData("accountant-a", HttpStatusCode.OK, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData("warden-a", HttpStatusCode.OK, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    public async Task Hostel_endpoints_enforce_role_matrix(
        string username,
        HttpStatusCode readStatus,
        HttpStatusCode mutationStatus,
        HttpStatusCode createStatus)
    {
        await _fixture.ResetAndSeedAsync();
        long hostelId;
        long foreignHostelId;
        await using (var context = _fixture.CreateDbContext())
        {
            var hostel = new Hostel
            {
                TenantId = _fixture.Data.TenantA.TenantId,
                HostelName = "RBAC hostel",
                HostelCode = "RBAC",
                Address = "Original address",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var foreignHostel = new Hostel
            {
                TenantId = _fixture.Data.TenantB.TenantId,
                HostelName = "Foreign RBAC hostel",
                HostelCode = "FOREIGN",
                Address = "Foreign address",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Hostels.AddRange(hostel, foreignHostel);
            await context.SaveChangesAsync();
            hostelId = hostel.HostelId;
            foreignHostelId = foreignHostel.HostelId;
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);
        var update = new
        {
            HostelName = "Updated RBAC hostel",
            HostelCode = "UPDATED",
            Address = "Updated address"
        };
        var create = new
        {
            TenantId = _fixture.Data.TenantB.TenantId,
            HostelName = "Platform RBAC hostel",
            HostelCode = "PLATFORM-RBAC",
            Address = "Platform address"
        };

        Assert.Equal(createStatus, (await client.PostAsJsonAsync("/api/Hostel", create)).StatusCode);
        Assert.Equal(readStatus, (await client.GetAsync("/api/Hostel")).StatusCode);
        Assert.Equal(readStatus, (await client.GetAsync($"/api/Hostel/{hostelId}")).StatusCode);
        Assert.Equal(mutationStatus,
            (await client.PutAsJsonAsync($"/api/Hostel/{hostelId}", update)).StatusCode);
        Assert.Equal(mutationStatus,
            (await client.PatchAsync($"/api/Hostel/{hostelId}/deactivate", null)).StatusCode);

        if (readStatus == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.GetAsync($"/api/Hostel/{foreignHostelId}")).StatusCode);
        }
        if (mutationStatus == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.PutAsJsonAsync($"/api/Hostel/{foreignHostelId}", update)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.PatchAsync($"/api/Hostel/{foreignHostelId}/deactivate", null)).StatusCode);
        }

        await using var verify = _fixture.CreateDbContext();
        var stored = await verify.Hostels.SingleAsync(item => item.HostelId == hostelId);
        Assert.Equal(mutationStatus == HttpStatusCode.OK ? update.HostelName : "RBAC hostel",
            stored.HostelName);
        Assert.Equal(mutationStatus == HttpStatusCode.OK ? update.HostelCode : "RBAC",
            stored.HostelCode);
        Assert.Equal(mutationStatus == HttpStatusCode.OK ? update.Address : "Original address",
            stored.Address);
        Assert.Equal(mutationStatus != HttpStatusCode.OK, stored.IsActive);
        Assert.Equal(createStatus == HttpStatusCode.OK,
            await verify.Hostels.IgnoreQueryFilters().AnyAsync(item =>
                item.HostelCode == "PLATFORM-RBAC" &&
                item.TenantId == _fixture.Data.TenantB.TenantId));
        var foreign = await verify.Hostels
            .IgnoreQueryFilters()
            .SingleAsync(item => item.HostelId == foreignHostelId);
        Assert.Equal("Foreign RBAC hostel", foreign.HostelName);
        Assert.True(foreign.IsActive);
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Bed_allocation_endpoints_enforce_role_matrix(
        string username,
        HttpStatusCode expectedStatus)
    {
        await _fixture.ResetAndSeedAsync();
        var source = _fixture.Data.StudentA;
        var occupiedBed = _fixture.Data.OccupiedBedA;
        var availableBed = _fixture.Data.AvailableBedA;
        long otherStudentId;
        await using (var context = _fixture.CreateDbContext())
        {
            var otherStudent = new Student
            {
                TenantId = source.TenantId,
                StudentCode = "SEED-STU-000002",
                BranchId = source.BranchId,
                RoomId = source.RoomId,
                BedId = availableBed.BedId,
                FullName = "RBAC allocation student",
                MobileNumber = "9000000099",
                Email = "rbac-allocation@integration.test",
                Address = "RBAC address",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Students.Add(otherStudent);
            context.BedAllocations.Add(new BedAllocation
            {
                TenantId = source.TenantId,
                StudentId = source.StudentId,
                BedId = occupiedBed.BedId,
                AllocatedDate = DateTime.UtcNow,
                IsActive = true
            });
            await context.SaveChangesAsync();
            otherStudentId = otherStudent.StudentId;
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);
        Assert.Equal(expectedStatus,
            (await client.PostAsync(
                $"/api/BedAllocation/allocate?studentId={otherStudentId}&bedId={availableBed.BedId}",
                null)).StatusCode);
        Assert.Equal(expectedStatus,
            (await client.PostAsync(
                $"/api/BedAllocation/checkout?studentId={source.StudentId}", null)).StatusCode);

        if (expectedStatus == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.PostAsync(
                    $"/api/BedAllocation/allocate?studentId={_fixture.Data.StudentB.StudentId}&bedId={availableBed.BedId}",
                    null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.PostAsync(
                    $"/api/BedAllocation/checkout?studentId={_fixture.Data.StudentB.StudentId}",
                    null)).StatusCode);
        }

        await using var verify = _fixture.CreateDbContext();
        var originalAllocation = await verify.BedAllocations.SingleAsync(
            item => item.StudentId == source.StudentId);
        Assert.Equal(expectedStatus != HttpStatusCode.OK, originalAllocation.IsActive);
        Assert.Equal(expectedStatus == HttpStatusCode.OK,
            await verify.BedAllocations.AnyAsync(item =>
                item.StudentId == otherStudentId &&
                item.BedId == availableBed.BedId &&
                item.IsActive));
        Assert.Equal(expectedStatus == HttpStatusCode.OK,
            (await verify.Beds.SingleAsync(item => item.BedId == availableBed.BedId)).IsOccupied);
        Assert.Equal(expectedStatus != HttpStatusCode.OK,
            (await verify.Beds.SingleAsync(item => item.BedId == occupiedBed.BedId)).IsOccupied);
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData("accountant-a", HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    public async Task Bed_and_room_endpoints_enforce_role_matrix(
        string username,
        HttpStatusCode readStatus,
        HttpStatusCode writeStatus)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);
        var student = _fixture.Data.StudentA;
        var bed = _fixture.Data.AvailableBedA;
        var foreignBed = _fixture.Data.BedB;
        var foreignStudent = _fixture.Data.StudentB;

        Assert.Equal(readStatus, (await client.GetAsync("/api/Bed")).StatusCode);
        Assert.Equal(readStatus, (await client.GetAsync($"/api/Bed/{bed.BedId}")).StatusCode);
        Assert.Equal(readStatus, (await client.GetAsync($"/api/Bed/room/{student.RoomId}")).StatusCode);
        Assert.Equal(readStatus, (await client.GetAsync("/api/Room")).StatusCode);
        Assert.Equal(readStatus, (await client.GetAsync($"/api/Room/{student.RoomId}")).StatusCode);
        Assert.Equal(readStatus, (await client.GetAsync($"/api/Room/branch/{student.BranchId}")).StatusCode);

        Assert.Equal(writeStatus, (await client.PostAsJsonAsync("/api/Bed", new
        {
            RoomId = student.RoomId,
            BedNumber = "RBAC new bed"
        })).StatusCode);
        Assert.Equal(writeStatus, (await client.PutAsJsonAsync($"/api/Bed/{bed.BedId}", new
        {
            BedNumber = "RBAC updated bed"
        })).StatusCode);
        Assert.Equal(writeStatus,
            (await client.PatchAsync($"/api/Bed/{bed.BedId}/deactivate", null)).StatusCode);
        Assert.Equal(writeStatus, (await client.PostAsJsonAsync("/api/Room", new
        {
            BranchId = student.BranchId,
            RoomNumber = "RBAC new room",
            Capacity = 2
        })).StatusCode);
        Assert.Equal(writeStatus, (await client.PutAsJsonAsync($"/api/Room/{student.RoomId}", new
        {
            RoomNumber = "RBAC updated room",
            Capacity = 3
        })).StatusCode);
        Assert.Equal(writeStatus,
            (await client.PatchAsync($"/api/Room/{student.RoomId}/deactivate", null)).StatusCode);

        if (readStatus == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.GetAsync($"/api/Bed/{foreignBed.BedId}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.GetAsync($"/api/Room/{foreignStudent.RoomId}")).StatusCode);
        }

        if (writeStatus == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(
                $"/api/Bed/{foreignBed.BedId}", new { BedNumber = "foreign update" })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(
                $"/api/Room/{foreignStudent.RoomId}", new { RoomNumber = "foreign update", Capacity = 3 })).StatusCode);
        }

        await using var verify = _fixture.CreateDbContext();
        var allowed = writeStatus == HttpStatusCode.OK;
        Assert.Equal(allowed, await verify.Beds.AnyAsync(item => item.BedNumber == "RBAC new bed"));
        Assert.Equal(allowed, await verify.Rooms.AnyAsync(item => item.RoomNumber == "RBAC new room"));
        var storedBed = await verify.Beds.SingleAsync(item => item.BedId == bed.BedId);
        Assert.Equal(allowed ? "RBAC updated bed" : bed.BedNumber, storedBed.BedNumber);
        Assert.Equal(!allowed, storedBed.IsActive);
        var storedRoom = await verify.Rooms.SingleAsync(item => item.RoomId == student.RoomId);
        Assert.Equal(allowed ? "RBAC updated room" : "A-101", storedRoom.RoomNumber);
        Assert.Equal(!allowed, storedRoom.IsActive);
        Assert.Equal(foreignBed.BedNumber,
            (await verify.Beds
                .IgnoreQueryFilters()
                .SingleAsync(item => item.BedId == foreignBed.BedId)).BedNumber);
        Assert.Equal("B-101",
            (await verify.Rooms
                .IgnoreQueryFilters()
                .SingleAsync(item => item.RoomId == foreignStudent.RoomId)).RoomNumber);
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Operational_endpoints_enforce_role_matrix(
        string username,
        HttpStatusCode expectedStatus)
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var studentId = _fixture.Data.StudentA.StudentId;
        long visitorId;
        long complaintId;
        long foreignVisitorId;
        long foreignComplaintId;
        await using (var context = _fixture.CreateDbContext())
        {
            visitorId = await context.Visitors.Where(item => item.TenantId == tenantId)
                .Select(item => item.VisitorId).SingleAsync();
            complaintId = await context.Complaints.Where(item => item.TenantId == tenantId)
                .Select(item => item.ComplaintId).SingleAsync();
            foreignVisitorId = await context.Visitors.IgnoreQueryFilters()
                .Where(item => item.TenantId == _fixture.Data.TenantB.TenantId)
                .Select(item => item.VisitorId).SingleAsync();
            foreignComplaintId = await context.Complaints.IgnoreQueryFilters()
                .Where(item => item.TenantId == _fixture.Data.TenantB.TenantId)
                .Select(item => item.ComplaintId).SingleAsync();
        }

        await _fixture.LinkBranchToHostelAsync(tenantId, _fixture.Data.StudentA.BranchId);
        await _fixture.ClearAttendanceAsync(studentId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);
        Assert.Equal(expectedStatus, (await client.PostAsJsonAsync("/api/Attendance/mark", new
        {
            StudentId = studentId, IsPresent = true, Remarks = "RBAC attendance"
        })).StatusCode);
        Assert.Equal(expectedStatus, (await client.GetAsync($"/api/Attendance/student/{studentId}")).StatusCode);
        Assert.Equal(expectedStatus, (await client.GetAsync("/api/Attendance/date/2026-01-01T00:00:00Z")).StatusCode);
        Assert.Equal(expectedStatus, (await client.GetAsync("/api/Attendance/analytics/summary")).StatusCode);
        Assert.Equal(expectedStatus, (await client.GetAsync(
            "/api/Attendance/analytics/range?fromDate=2026-01-01T00:00:00Z&toDate=2026-01-31T00:00:00Z")).StatusCode);
        Assert.Equal(expectedStatus, (await client.GetAsync(
            "/api/Attendance/analytics/monthly?month=1&year=2026")).StatusCode);

        Assert.Equal(expectedStatus, (await client.PostAsJsonAsync("/api/Visitor/checkin", new
        {
            StudentId = studentId, VisitorName = "RBAC visitor", MobileNumber = "9000000099",
            Relation = "Test", Remarks = "RBAC visitor"
        })).StatusCode);
        Assert.Equal(expectedStatus, (await client.GetAsync($"/api/Visitor/{visitorId}")).StatusCode);
        Assert.Equal(expectedStatus, (await client.GetAsync($"/api/Visitor/student/{studentId}")).StatusCode);
        Assert.Equal(expectedStatus, (await client.PatchAsync($"/api/Visitor/{visitorId}/checkout", null)).StatusCode);

        Assert.Equal(expectedStatus, (await client.PostAsJsonAsync("/api/Complaint", new
        {
            StudentId = studentId, Title = "RBAC complaint", Description = "Test", Category = "General"
        })).StatusCode);
        Assert.Equal(expectedStatus, (await client.GetAsync("/api/Complaint")).StatusCode);
        Assert.Equal(expectedStatus, (await client.GetAsync($"/api/Complaint/{complaintId}")).StatusCode);
        Assert.Equal(expectedStatus, (await client.GetAsync($"/api/Complaint/student/{studentId}")).StatusCode);
        Assert.Equal(expectedStatus, (await client.PatchAsync($"/api/Complaint/{complaintId}/resolve", null)).StatusCode);

        if (expectedStatus == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.GetAsync($"/api/Visitor/{foreignVisitorId}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.GetAsync($"/api/Complaint/{foreignComplaintId}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/Attendance/mark", new
            {
                StudentId = _fixture.Data.StudentB.StudentId, IsPresent = true
            })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/Visitor/checkin", new
            {
                StudentId = _fixture.Data.StudentB.StudentId, VisitorName = "Foreign visitor",
                MobileNumber = "9000000099", Relation = "Test"
            })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/Complaint", new
            {
                StudentId = _fixture.Data.StudentB.StudentId, Title = "Foreign complaint",
                Description = "Test", Category = "General"
            })).StatusCode);
        }

        await using var verify = _fixture.CreateDbContext();
        var allowed = expectedStatus == HttpStatusCode.OK;
        Assert.Equal(allowed, await verify.Attendances.AnyAsync(item => item.Remarks == "RBAC attendance"));
        Assert.Equal(allowed, await verify.Visitors.AnyAsync(item => item.VisitorName == "RBAC visitor"));
        Assert.Equal(allowed, await verify.Complaints.AnyAsync(item => item.Title == "RBAC complaint"));
        Assert.Equal(!allowed, (await verify.Visitors.SingleAsync(item => item.VisitorId == visitorId)).IsInsideCampus);
        Assert.Equal(allowed ? "Resolved" : "Open",
            (await verify.Complaints.SingleAsync(item => item.ComplaintId == complaintId)).Status);
    }

    [Fact]
    public async Task Bed_room_and_operational_endpoints_require_authentication()
    {
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();
        var routes = new (HttpMethod Method, string Path)[]
        {
            (HttpMethod.Post, "/api/Bed"), (HttpMethod.Get, "/api/Bed"),
            (HttpMethod.Get, "/api/Bed/1"), (HttpMethod.Get, "/api/Bed/room/1"),
            (HttpMethod.Put, "/api/Bed/1"), (HttpMethod.Patch, "/api/Bed/1/deactivate"),
            (HttpMethod.Post, "/api/Room"), (HttpMethod.Get, "/api/Room"),
            (HttpMethod.Get, "/api/Room/1"), (HttpMethod.Get, "/api/Room/branch/1"),
            (HttpMethod.Put, "/api/Room/1"), (HttpMethod.Patch, "/api/Room/1/deactivate"),
            (HttpMethod.Post, "/api/Attendance/mark"), (HttpMethod.Get, "/api/Attendance/student/1"),
            (HttpMethod.Get, "/api/Attendance/date/2026-01-01"), (HttpMethod.Get, "/api/Attendance/analytics/summary"),
            (HttpMethod.Get, "/api/Attendance/analytics/range"), (HttpMethod.Get, "/api/Attendance/analytics/monthly"),
            (HttpMethod.Post, "/api/Visitor/checkin"), (HttpMethod.Patch, "/api/Visitor/1/checkout"),
            (HttpMethod.Get, "/api/Visitor/1"), (HttpMethod.Get, "/api/Visitor/student/1"),
            (HttpMethod.Post, "/api/Complaint"), (HttpMethod.Get, "/api/Complaint"),
            (HttpMethod.Get, "/api/Complaint/1"), (HttpMethod.Get, "/api/Complaint/student/1"),
            (HttpMethod.Patch, "/api/Complaint/1/resolve")
        };

        foreach (var (method, path) in routes)
        {
            using var request = new HttpRequestMessage(method, path);
            if (method == HttpMethod.Post || method == HttpMethod.Put)
            {
                request.Content = JsonContent.Create(new { });
            }
            using var response = await client.SendAsync(request);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized,
                $"{method} {path} returned {response.StatusCode}.");
        }
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    public async Task Inventory_endpoints_enforce_roles_and_tenant_isolation(
        string username, HttpStatusCode readStatus, HttpStatusCode createStatus)
    {
        await _fixture.ResetAndSeedAsync();
        long ownItemId;
        long foreignItemId;
        await using (var context = _fixture.CreateDbContext())
        {
            var own = new InventoryItem
            {
                TenantId = _fixture.Data.TenantA.TenantId,
                ItemName = "Own inventory",
                PurchaseDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
            var foreign = new InventoryItem
            {
                TenantId = _fixture.Data.TenantB.TenantId,
                ItemName = "Foreign inventory",
                PurchaseDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
            context.InventoryItems.AddRange(own, foreign);
            await context.SaveChangesAsync();
            ownItemId = own.ItemId;
            foreignItemId = foreign.ItemId;
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);
        using var list = await client.GetAsync("/api/Inventory");
        Assert.Equal(readStatus, list.StatusCode);
        Assert.Equal(readStatus, (await client.GetAsync($"/api/Inventory/{ownItemId}")).StatusCode);
        if (readStatus == HttpStatusCode.OK)
        {
            var payload = await list.Content.ReadFromJsonAsync<ApiResponse<List<InventoryItem>>>();
            Assert.NotNull(payload?.Data);
            Assert.Contains(payload.Data, item => item.ItemId == ownItemId);
            Assert.DoesNotContain(payload.Data, item => item.ItemId == foreignItemId);
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.GetAsync($"/api/Inventory/{foreignItemId}")).StatusCode);
        }

        Assert.Equal(createStatus, (await client.PostAsJsonAsync("/api/Inventory", new
        {
            ItemName = "RBAC inventory",
            Category = "Test",
            SerialNumber = "RBAC-1",
            Quantity = 1,
            PurchaseDate = DateTime.UtcNow
        })).StatusCode);
        await using var verify = _fixture.CreateDbContext();
        Assert.Equal(createStatus == HttpStatusCode.OK,
            await verify.InventoryItems.AnyAsync(item =>
                item.TenantId == _fixture.Data.TenantA.TenantId && item.ItemName == "RBAC inventory"));
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData("warden-a", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    public async Task User_endpoints_enforce_roles_self_access_and_tenant_isolation(
        string username, HttpStatusCode otherUserStatus, HttpStatusCode adminStatus)
    {
        await _fixture.ResetAndSeedAsync();
        var caller = _fixture.Data.Users[username];
        var other = _fixture.Data.Users[username == "warden-a" ? "admin-a" : "warden-a"];
        var target = _fixture.Data.Users["accountant-a"];
        var roleTarget = _fixture.Data.Users["student-a"];
        var foreign = _fixture.Data.Users["superadmin-b"];
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(caller);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/User/{caller.UserId}")).StatusCode);
        Assert.Equal(otherUserStatus, (await client.GetAsync($"/api/User/{other.UserId}")).StatusCode);
        Assert.Equal(otherUserStatus == HttpStatusCode.OK ? HttpStatusCode.NotFound : HttpStatusCode.Forbidden,
            (await client.GetAsync($"/api/User/{foreign.UserId}")).StatusCode);
        Assert.Equal(adminStatus, (await client.GetAsync("/api/User/admin-test")).StatusCode);
        using var list = await client.GetAsync("/api/User");
        Assert.Equal(adminStatus, list.StatusCode);
        if (adminStatus == HttpStatusCode.OK)
        {
            Assert.DoesNotContain(foreign.Username, await list.Content.ReadAsStringAsync());
        }

        Assert.Equal(adminStatus, (await client.PostAsJsonAsync("/api/User", new
        {
            TenantId = _fixture.Data.TenantA.TenantId,
            Username = "rbac-new-user",
            Password = TestDataSeeder.Password,
            FullName = "RBAC new user",
            Email = "rbac-new-user@integration.test",
            Phone = "9000000099",
            RoleId = caller.RoleId
        })).StatusCode);
        var assignmentStatus = username == "admin-a" ? HttpStatusCode.Forbidden : adminStatus;
        Assert.Equal(assignmentStatus, (await client.PutAsJsonAsync("/api/User/assign-role", new
        {
            UserId = roleTarget.UserId,
            RoleId = _fixture.Data.Users["warden-a"].RoleId
        })).StatusCode);
        Assert.Equal(adminStatus, (await client.PutAsJsonAsync($"/api/User/{target.UserId}", new
        {
            FullName = "RBAC updated user", Email = target.Email, Phone = "9000000099"
        })).StatusCode);
        Assert.Equal(adminStatus,
            (await client.PatchAsync($"/api/User/{target.UserId}/deactivate", null)).StatusCode);

        if (adminStatus == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(
                $"/api/User/{foreign.UserId}", new { FullName = "Foreign update", Email = foreign.Email, Phone = "9000000099" })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.PatchAsync($"/api/User/{foreign.UserId}/deactivate", null)).StatusCode);
        }

        await using var verify = _fixture.CreateDbContext();
        var allowed = adminStatus == HttpStatusCode.OK;
        Assert.Equal(allowed, await verify.Users.AnyAsync(user => user.Username == "rbac-new-user"));
        var storedTarget = await verify.Users.SingleAsync(user => user.UserId == target.UserId);
        Assert.Equal(allowed ? "RBAC updated user" : target.FullName, storedTarget.FullName);
        Assert.Equal(!allowed, storedTarget.IsActive);
        Assert.Equal(allowed ? _fixture.Data.Users["warden-a"].RoleId : roleTarget.RoleId,
            (await verify.Users.SingleAsync(user => user.UserId == roleTarget.UserId)).RoleId);
        var storedForeign = await verify.Users.SingleAsync(user => user.UserId == foreign.UserId);
        Assert.Equal(foreign.FullName, storedForeign.FullName);
        Assert.True(storedForeign.IsActive);
    }

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Notification_endpoints_enforce_roles_ownership_and_tenant_isolation(
        string username, HttpStatusCode createStatus)
    {
        await _fixture.ResetAndSeedAsync();
        var caller = _fixture.Data.Users[username];
        var other = _fixture.Data.Users[username == "warden-a" ? "admin-a" : "warden-a"];
        var foreign = _fixture.Data.Users["superadmin-b"];
        long ownId;
        long otherId;
        long foreignId;
        await using (var context = _fixture.CreateDbContext())
        {
            var own = new Notification { TenantId = caller.TenantId, UserId = caller.UserId, Title = "Own", CreatedAt = DateTime.UtcNow };
            var sameTenant = new Notification { TenantId = other.TenantId, UserId = other.UserId, Title = "Other", CreatedAt = DateTime.UtcNow };
            var otherTenant = new Notification { TenantId = foreign.TenantId, UserId = foreign.UserId, Title = "Foreign", CreatedAt = DateTime.UtcNow };
            context.Notifications.AddRange(own, sameTenant, otherTenant);
            await context.SaveChangesAsync();
            ownId = own.NotificationId;
            otherId = sameTenant.NotificationId;
            foreignId = otherTenant.NotificationId;
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(caller);
        using var list = await client.GetAsync("/api/Notification");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var payload = await list.Content.ReadFromJsonAsync<ApiResponse<List<Notification>>>();
        Assert.NotNull(payload?.Data);
        Assert.Contains(payload.Data, item => item.NotificationId == ownId);
        Assert.DoesNotContain(payload.Data, item => item.NotificationId == otherId || item.NotificationId == foreignId);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PatchAsync($"/api/Notification/{otherId}/read", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PatchAsync($"/api/Notification/{foreignId}/read", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PatchAsync($"/api/Notification/{long.MaxValue}/read", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Notification/{ownId}/read", null)).StatusCode);
        Assert.Equal(createStatus, (await client.PostAsJsonAsync("/api/Notification", new
        {
            UserId = other.UserId, Title = "RBAC notification", Message = "Test"
        })).StatusCode);

        await using var verify = _fixture.CreateDbContext();
        Assert.True((await verify.Notifications.SingleAsync(item => item.NotificationId == ownId)).IsRead);
        Assert.False((await verify.Notifications.SingleAsync(item => item.NotificationId == otherId)).IsRead);
        Assert.False((await verify.Notifications
            .IgnoreQueryFilters()
            .SingleAsync(item => item.NotificationId == foreignId)).IsRead);
        Assert.Equal(createStatus == HttpStatusCode.OK,
            await verify.Notifications.AnyAsync(item => item.Title == "RBAC notification" && item.TenantId == caller.TenantId));
    }

    [Fact]
    public async Task Inventory_user_and_notification_endpoints_require_authentication()
    {
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();
        var routes = new (HttpMethod Method, string Path)[]
        {
            (HttpMethod.Get, "/api/Inventory"), (HttpMethod.Get, "/api/Inventory/1"),
            (HttpMethod.Post, "/api/Inventory"),
            (HttpMethod.Get, "/api/User/1"), (HttpMethod.Get, "/api/User/admin-test"),
            (HttpMethod.Get, "/api/User"), (HttpMethod.Post, "/api/User"),
            (HttpMethod.Put, "/api/User/assign-role"), (HttpMethod.Put, "/api/User/1"),
            (HttpMethod.Patch, "/api/User/1/deactivate"),
            (HttpMethod.Post, "/api/Notification"), (HttpMethod.Get, "/api/Notification"),
            (HttpMethod.Patch, "/api/Notification/1/read")
        };
        foreach (var (method, path) in routes)
        {
            using var request = new HttpRequestMessage(method, path);
            if (method == HttpMethod.Post || method == HttpMethod.Put)
            {
                request.Content = JsonContent.Create(new { });
            }
            using var response = await client.SendAsync(request);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized,
                $"{method} {path} returned {response.StatusCode}.");
        }
    }

    [Fact]
    public async Task Hostel_and_bed_allocation_endpoints_require_authentication()
    {
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/Hostel", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/Hostel")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/Hostel/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PutAsJsonAsync("/api/Hostel/1", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PatchAsync("/api/Hostel/1/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsync("/api/BedAllocation/allocate?studentId=1&bedId=1", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsync("/api/BedAllocation/checkout?studentId=1", null)).StatusCode);
    }

    [Fact]
    public async Task Student_endpoints_require_authentication()
    {
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/Student", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/Student")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/Student/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PutAsJsonAsync("/api/Student/1", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PatchAsync("/api/Student/1/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PatchAsync("/api/Student/1/reactivate", null)).StatusCode);
    }

    [Fact]
    public async Task Financial_endpoints_require_authentication()
    {
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/FeeAssignment", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/FeeCollection/pay", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/FeeCollection/student/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/Finance/student/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/RecoveryCase", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PutAsJsonAsync("/api/RecoveryCase/1/status", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/RecoveryCase")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/RecoveryCase/dashboard")).StatusCode);
    }
}
