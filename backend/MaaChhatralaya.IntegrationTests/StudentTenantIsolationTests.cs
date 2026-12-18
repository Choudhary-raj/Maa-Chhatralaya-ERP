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

    [Theory]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.OK)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Student_code_lookup_uses_existing_read_roles(string username, HttpStatusCode expected)
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);

        var response = await client.GetAsync("/api/Student/by-code/seed-stu-000001");

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.OK)
        {
            var data = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
            Assert.Equal(_fixture.Data.StudentA.StudentId, data.GetProperty("studentId").GetInt64());
            Assert.Equal("SEED-STU-000001", data.GetProperty("studentCode").GetString());
        }
    }

    [Fact]
    public async Task Student_code_lookup_is_exact_case_insensitive_and_tenant_scoped()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var clientA = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        using var clientB = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-b"]);

        var ownA = await clientA.GetFromJsonAsync<JsonElement>("/api/Student/by-code/SeEd-StU-000001");
        var ownB = await clientB.GetFromJsonAsync<JsonElement>("/api/Student/by-code/seed-stu-000001");
        Assert.Equal(_fixture.Data.StudentA.StudentId, ownA.GetProperty("data").GetProperty("studentId").GetInt64());
        Assert.Equal(_fixture.Data.StudentB.StudentId, ownB.GetProperty("data").GetProperty("studentId").GetInt64());

        await using (var context = _fixture.CreateDbContextForTenant(_fixture.Data.TenantB.TenantId))
        {
            var foreign = await context.Students.SingleAsync();
            foreign.StudentCode = "Foreign-Stu-000001";
            await context.SaveChangesAsync();
        }

        var foreignResponse = await clientA.GetAsync("/api/Student/by-code/foreign-stu-000001");
        var missingResponse = await clientA.GetAsync("/api/Student/by-code/missing-stu-000001");
        Assert.Equal(HttpStatusCode.NotFound, foreignResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
        Assert.Equal(await missingResponse.Content.ReadAsStringAsync(),
            await foreignResponse.Content.ReadAsStringAsync());

        var mixedStoredCode = await clientB.GetFromJsonAsync<JsonElement>(
            "/api/Student/by-code/FOREIGN-STU-000001");
        Assert.Equal(_fixture.Data.StudentB.StudentId,
            mixedStoredCode.GetProperty("data").GetProperty("studentId").GetInt64());
        await using (var context = _fixture.CreateDbContext())
        {
            var student = await context.Students.SingleAsync();
            student.StudentCode = "MCH-STU-000001";
            await context.SaveChangesAsync();
        }
        var knownCode = await clientA.GetFromJsonAsync<JsonElement>(
            "/api/Student/by-code/mch-stu-000001");
        Assert.Equal("MCH-STU-000001",
            knownCode.GetProperty("data").GetProperty("studentCode").GetString());
        foreach (var partialOrPattern in new[] { "MCH-STU", "M_H-STU-000001", "M%25-STU-000001" })
        {
            Assert.Equal(HttpStatusCode.NotFound,
                (await clientA.GetAsync($"/api/Student/by-code/{partialOrPattern}")).StatusCode);
        }

        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync("/api/Student/by-code/SEED-STU-000001")).StatusCode);
    }

    [Fact]
    public async Task Student_code_lookup_treats_wildcard_characters_literally()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            var student = await context.Students.SingleAsync();
            student.StudentCode = "MCH_%-STU-000001";
            await context.SaveChangesAsync();
        }
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        var result = await client.GetFromJsonAsync<JsonElement>(
            "/api/Student/by-code/MCH_%25-STU-000001");

        Assert.Equal(_fixture.Data.StudentA.StudentId,
            result.GetProperty("data").GetProperty("studentId").GetInt64());
    }

    [Fact]
    public async Task Student_code_lookup_does_not_choose_between_case_only_duplicates()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            var student = _fixture.Data.StudentA;
            context.Students.Add(new Student
            {
                TenantId = student.TenantId,
                StudentCode = "seed-stu-000001",
                BranchId = student.BranchId,
                RoomId = student.RoomId,
                BedId = student.BedId,
                FullName = "Duplicate case code",
                CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        var response = await client.GetAsync("/api/Student/by-code/SEED-STU-000001");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    [Fact]
    public async Task Swagger_documents_student_code_lookup()
    {
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var operation = document.RootElement.GetProperty("paths")
            .GetProperty("/api/Student/by-code/{studentCode}").GetProperty("get");
        Assert.Contains("StudentCode", operation.GetProperty("summary").GetString());
        Assert.Contains("case-insensitively", operation.GetProperty("description").GetString());
        var responses = operation.GetProperty("responses");
        Assert.True(responses.TryGetProperty("200", out _));
        Assert.True(responses.TryGetProperty("404", out _));
        Assert.True(responses.TryGetProperty("401", out _));
        Assert.True(responses.TryGetProperty("403", out _));
    }

    [Fact]
    public async Task Student_creation_accepts_same_tenant_references()
    {
        await _fixture.ResetAndSeedAsync();
        // A new admission needs a branch linked to an active hostel.
        await _fixture.LinkBranchToHostelAsync(_fixture.Data.TenantA.TenantId, _fixture.Data.StudentA.BranchId);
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

    [Theory]
    [InlineData("room-branch")]
    [InlineData("bed-room")]
    public async Task Student_creation_rejects_mismatched_parent_references(
        string mismatch)
    {
        await _fixture.ResetAndSeedAsync();
        // A new admission needs a branch linked to an active hostel.
        await _fixture.LinkBranchToHostelAsync(_fixture.Data.TenantA.TenantId, _fixture.Data.StudentA.BranchId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var source = _fixture.Data.StudentA;
        long alternateRoomId;
        long alternateBedId;

        await using (var context = _fixture.CreateDbContext())
        {
            var branch = new Branch
            {
                TenantId = source.TenantId,
                BranchCode = "BR-ALT",
                BranchName = "Alternate branch",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Branches.Add(branch);
            await context.SaveChangesAsync();

            var room = new Room
            {
                TenantId = source.TenantId,
                BranchId = branch.BranchId,
                RoomNumber = "ALT-ROOM",
                Capacity = 2,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Rooms.Add(room);
            await context.SaveChangesAsync();
            alternateRoomId = room.RoomId;

            var bed = new Bed
            {
                TenantId = source.TenantId,
                RoomId = room.RoomId,
                BedNumber = "ALT-BED",
                IsOccupied = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Beds.Add(bed);
            await context.SaveChangesAsync();
            alternateBedId = bed.BedId;
        }

        var request = mismatch == "room-branch"
            ? CreateRequest(source.BranchId, alternateRoomId, alternateBedId)
            : CreateRequest(source.BranchId, source.RoomId, alternateBedId);
        var response = await client.PostAsJsonAsync("/api/Student", request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("BUSINESS_RULE", error.GetProperty("ErrorCode").GetString());
        await using var verify = _fixture.CreateDbContext();
        Assert.False(await verify.Students.AnyAsync(
            item => item.FullName == "New integration student"));
    }

    [Fact]
    public async Task Student_creation_requires_a_preprovisioned_series()
    {
        await _fixture.ResetAndSeedAsync();
        // A new admission needs a branch linked to an active hostel.
        await _fixture.LinkBranchToHostelAsync(_fixture.Data.TenantA.TenantId, _fixture.Data.StudentA.BranchId);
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
        // A new admission needs a branch linked to an active hostel.
        await _fixture.LinkBranchToHostelAsync(_fixture.Data.TenantA.TenantId, _fixture.Data.StudentA.BranchId);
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
        // A new admission needs a branch linked to an active hostel.
        await _fixture.LinkBranchToHostelAsync(_fixture.Data.TenantA.TenantId, _fixture.Data.StudentA.BranchId);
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
        // A new admission needs a branch linked to an active hostel.
        await _fixture.LinkBranchToHostelAsync(_fixture.Data.TenantA.TenantId, _fixture.Data.StudentA.BranchId);
        await _fixture.LinkBranchToHostelAsync(_fixture.Data.TenantB.TenantId, _fixture.Data.StudentB.BranchId);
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
        // A new admission needs a branch linked to an active hostel.
        await _fixture.LinkBranchToHostelAsync(_fixture.Data.TenantA.TenantId, _fixture.Data.StudentA.BranchId);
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
        // A new admission needs a branch linked to an active hostel.
        await _fixture.LinkBranchToHostelAsync(_fixture.Data.TenantA.TenantId, _fixture.Data.StudentA.BranchId);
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
