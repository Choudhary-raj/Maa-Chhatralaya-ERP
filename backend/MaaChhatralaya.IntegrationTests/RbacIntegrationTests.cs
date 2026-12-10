using System.Net;
using System.Net.Http.Json;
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
    [InlineData("admin-a", HttpStatusCode.Forbidden)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Dashboard_requires_super_admin_role(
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
        Assert.Equal(financeStatus,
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

        var storedForeignStudent = await context.Students.SingleAsync(
            item => item.StudentId == foreignStudent.StudentId);
        Assert.Equal(foreignStudent.FullName, storedForeignStudent.FullName);
        Assert.Equal(foreignStudent.MobileNumber, storedForeignStudent.MobileNumber);
        Assert.Equal(foreignStudent.Email, storedForeignStudent.Email);
        Assert.Equal(foreignStudent.Address, storedForeignStudent.Address);
        Assert.Equal(foreignStudent.IsActive, storedForeignStudent.IsActive);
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
