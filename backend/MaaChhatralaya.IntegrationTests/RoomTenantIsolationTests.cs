using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class RoomTenantIsolationTests
{
    private readonly PostgresFixture _fixture;

    public RoomTenantIsolationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Room_creation_accepts_a_same_tenant_branch()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Room", new
        {
            BranchId = _fixture.Data.StudentA.BranchId,
            RoomNumber = "New integration room",
            Capacity = 2
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        var room = await context.Rooms.SingleAsync(
            item => item.RoomNumber == "New integration room");
        Assert.Equal(_fixture.Data.TenantA.TenantId, room.TenantId);
        Assert.Equal(_fixture.Data.StudentA.BranchId, room.BranchId);
    }

    [Fact]
    public async Task Room_creation_rejects_foreign_and_missing_branches()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var foreignResponse = await client.PostAsJsonAsync("/api/Room", new
        {
            BranchId = _fixture.Data.StudentB.BranchId,
            RoomNumber = "New integration room",
            Capacity = 2
        });
        var missingResponse = await client.PostAsJsonAsync("/api/Room", new
        {
            BranchId = long.MaxValue,
            RoomNumber = "New integration room",
            Capacity = 2
        });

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
        Assert.False(await context.Rooms.AnyAsync(
            item => item.RoomNumber == "New integration room"));
    }
}
