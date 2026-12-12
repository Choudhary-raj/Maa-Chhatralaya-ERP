using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class StudentTenantIsolationTests
{
    private readonly PostgresFixture _fixture;

    public StudentTenantIsolationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Student_creation_accepts_same_tenant_references()
    {
        await _fixture.ResetAndSeedAsync();
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync(
            "/api/Student",
            CreateRequest(
                _fixture.Data.StudentA.BranchId,
                _fixture.Data.StudentA.RoomId,
                _fixture.Data.AvailableBedA.BedId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(result.GetProperty("data").GetBoolean());
        Assert.Equal("MCH-STU-000001", result.GetProperty("studentCode").GetString());
        await using var context = _fixture.CreateDbContext();
        var student = await context.Students.SingleAsync(
            item => item.FullName == "New integration student");
        Assert.Equal(_fixture.Data.TenantA.TenantId, student.TenantId);
        Assert.Equal(_fixture.Data.StudentA.BranchId, student.BranchId);
        Assert.Equal(_fixture.Data.StudentA.RoomId, student.RoomId);
        Assert.Equal(_fixture.Data.AvailableBedA.BedId, student.BedId);
        Assert.Equal("MCH-STU-000001", student.StudentCode);
        Assert.True(await context.AuditLogs.AnyAsync(item =>
            item.ModuleName == "Student" && item.ActionName == "Create" &&
            item.EntityId == student.StudentId));
    }

    [Fact]
    public async Task Student_creation_requires_a_preprovisioned_series()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var student = _fixture.Data.StudentA;

        var response = await client.PostAsJsonAsync("/api/Student",
            CreateRequest(student.BranchId, student.RoomId, _fixture.Data.AvailableBedA.BedId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.False(await context.Students.AnyAsync(item => item.FullName == "New integration student"));
        Assert.False(await context.NumberSeries.AnyAsync(series =>
            series.IdentifierType == IdentifierType.Student));
    }

    [Fact]
    public async Task Duplicate_student_code_rolls_back_the_number_and_student()
    {
        await _fixture.ResetAndSeedAsync();
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId, "SEED");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var student = _fixture.Data.StudentA;

        var response = await client.PostAsJsonAsync("/api/Student",
            CreateRequest(student.BranchId, student.RoomId, _fixture.Data.AvailableBedA.BedId));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        Assert.False(await context.Students.AnyAsync(item => item.FullName == "New integration student"));
        Assert.Equal(0, (await context.NumberSeries.SingleAsync(
            series => series.IdentifierType == IdentifierType.Student)).LastNumber);
        Assert.False(await context.AuditLogs.AnyAsync(
            item => item.ModuleName == "Student" && item.ActionName == "Create"));
    }

    [Fact]
    public async Task Audit_failure_rolls_back_the_number_and_student()
    {
        await _fixture.ResetAndSeedAsync();
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var authenticated = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var failingAudit = new FailingAuditLogService();
        using var failingFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IAuditLogService>(failingAudit)));
        using var client = failingFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = authenticated.DefaultRequestHeaders.Authorization;
        var student = _fixture.Data.StudentA;

        var response = await client.PostAsJsonAsync("/api/Student",
            CreateRequest(student.BranchId, student.RoomId, student.BedId));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.True(failingAudit.EntityId > 0);
        await using var context = _fixture.CreateDbContext();
        Assert.False(await context.Students.AnyAsync(item => item.FullName == "New integration student"));
        Assert.Equal(0, (await context.NumberSeries.SingleAsync(
            series => series.IdentifierType == IdentifierType.Student)).LastNumber);
    }

    [Fact]
    public async Task Student_codes_use_the_authenticated_tenants_series()
    {
        await _fixture.ResetAndSeedAsync();
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId, "A");
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantB.TenantId, "B");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var clientA = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        using var clientB = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-b"]);
        var a = _fixture.Data.StudentA;
        var b = _fixture.Data.StudentB;

        var responseA = await clientA.PostAsJsonAsync("/api/Student",
            CreateRequest(a.BranchId, a.RoomId, a.BedId));
        var responseB = await clientB.PostAsJsonAsync("/api/Student",
            CreateRequest(b.BranchId, b.RoomId, b.BedId));

        Assert.Equal(HttpStatusCode.OK, responseA.StatusCode);
        Assert.Equal(HttpStatusCode.OK, responseB.StatusCode);
        Assert.Equal("A-STU-000001",
            (await responseA.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("studentCode").GetString());
        Assert.Equal("B-STU-000001",
            (await responseB.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("studentCode").GetString());
    }

    [Fact]
    public async Task Concurrent_student_creations_return_distinct_codes()
    {
        await _fixture.ResetAndSeedAsync();
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var student = _fixture.Data.StudentA;

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            client.PostAsJsonAsync("/api/Student",
                CreateRequest(student.BranchId, student.RoomId, student.BedId))));
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var codes = await Task.WhenAll(responses.Select(async response =>
            (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("studentCode").GetString()));
        Assert.Equal(5, codes.Distinct().Count());
        Assert.Contains("MCH-STU-000001", codes);
        Assert.Contains("MCH-STU-000005", codes);
    }

    [Theory]
    [InlineData("branch")]
    [InlineData("room")]
    [InlineData("bed")]
    public async Task Student_creation_rejects_foreign_and_missing_references(
        string reference)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var own = _fixture.Data.StudentA;
        var foreign = _fixture.Data.StudentB;

        object Request(long branchId, long roomId, long bedId) =>
            CreateRequest(branchId, roomId, bedId);

        var foreignResponse = await client.PostAsJsonAsync(
            "/api/Student",
            Request(
                reference == "branch" ? foreign.BranchId : own.BranchId,
                reference == "room" ? foreign.RoomId : own.RoomId,
                reference == "bed" ? foreign.BedId : own.BedId));
        var missingResponse = await client.PostAsJsonAsync(
            "/api/Student",
            Request(
                reference == "branch" ? long.MaxValue : own.BranchId,
                reference == "room" ? long.MaxValue : own.RoomId,
                reference == "bed" ? long.MaxValue : own.BedId));

        Assert.Equal(HttpStatusCode.NotFound, foreignResponse.StatusCode);
        Assert.Equal(foreignResponse.StatusCode, missingResponse.StatusCode);
        var foreignError = await foreignResponse.Content.ReadFromJsonAsync<JsonElement>();
        var missingError = await missingResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("NOT_FOUND", foreignError.GetProperty("ErrorCode").GetString());
        Assert.Equal(
            foreignError.GetProperty("ErrorCode").GetString(),
            missingError.GetProperty("ErrorCode").GetString());
        Assert.Equal(
            foreignError.GetProperty("Message").GetString(),
            missingError.GetProperty("Message").GetString());

        await using var context = _fixture.CreateDbContext();
        Assert.False(await context.Students.AnyAsync(
            item => item.FullName == "New integration student"));
        Assert.False(await context.AuditLogs.AnyAsync(
            item => item.ModuleName == "Student" && item.ActionName == "Create"));
    }

    private static object CreateRequest(long branchId, long roomId, long bedId) =>
        new
        {
            BranchId = branchId,
            RoomId = roomId,
            BedId = bedId,
            FullName = "New integration student",
            MobileNumber = "9000000010",
            Email = "new-student@integration.test",
            Address = "Integration test address"
        };

    private sealed class FailingAuditLogService : IAuditLogService
    {
        public long EntityId { get; private set; }

        public Task LogAsync(string moduleName, string actionName, string entityName,
            long entityId, string description)
        {
            EntityId = entityId;
            throw new InvalidOperationException("Simulated audit failure.");
        }

        public Task LogForUserAsync(long userId, long tenantId, string moduleName,
            string actionName, string entityName, long entityId, string description) =>
            throw new NotSupportedException();

        public Task<List<AuditLog>> GetRecentAsync() => throw new NotSupportedException();
    }
}
