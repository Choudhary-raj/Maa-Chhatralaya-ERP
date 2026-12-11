using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class BedTenantIsolationTests
{
    private readonly PostgresFixture _fixture;

    public BedTenantIsolationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Bed_creation_accepts_a_same_tenant_room()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Bed", new
        {
            RoomId = _fixture.Data.AvailableBedA.RoomId,
            BedNumber = "New integration bed"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        var bed = await context.Beds.SingleAsync(
            item => item.BedNumber == "New integration bed");
        Assert.Equal(_fixture.Data.TenantA.TenantId, bed.TenantId);
        Assert.Equal(_fixture.Data.AvailableBedA.RoomId, bed.RoomId);
    }

    [Fact]
    public async Task Bed_creation_rejects_foreign_and_missing_rooms()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);

        var foreignResponse = await client.PostAsJsonAsync("/api/Bed", new
        {
            RoomId = _fixture.Data.BedB.RoomId,
            BedNumber = "New integration bed"
        });
        var missingResponse = await client.PostAsJsonAsync("/api/Bed", new
        {
            RoomId = long.MaxValue,
            BedNumber = "New integration bed"
        });

        Assert.Equal(HttpStatusCode.NotFound, foreignResponse.StatusCode);
        Assert.Equal(foreignResponse.StatusCode, missingResponse.StatusCode);
        var foreignError = await foreignResponse.Content.ReadFromJsonAsync<JsonElement>();
        var missingError = await missingResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("NOT_FOUND", foreignError.GetProperty("ErrorCode").GetString());
        Assert.Equal("Room not found.", foreignError.GetProperty("Message").GetString());
        Assert.False(string.IsNullOrWhiteSpace(foreignError.GetProperty("TraceId").GetString()));
        Assert.Equal(
            foreignError.GetProperty("ErrorCode").GetString(),
            missingError.GetProperty("ErrorCode").GetString());
        Assert.Equal(
            foreignError.GetProperty("Message").GetString(),
            missingError.GetProperty("Message").GetString());

        await using var context = _fixture.CreateDbContext();
        Assert.False(await context.Beds.AnyAsync(
            item => item.BedNumber == "New integration bed"));
    }
}
