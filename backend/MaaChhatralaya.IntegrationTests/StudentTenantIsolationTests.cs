using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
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
        await using var context = _fixture.CreateDbContext();
        var student = await context.Students.SingleAsync(
            item => item.FullName == "New integration student");
        Assert.Equal(_fixture.Data.TenantA.TenantId, student.TenantId);
        Assert.Equal(_fixture.Data.StudentA.BranchId, student.BranchId);
        Assert.Equal(_fixture.Data.StudentA.RoomId, student.RoomId);
        Assert.Equal(_fixture.Data.AvailableBedA.BedId, student.BedId);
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
}
