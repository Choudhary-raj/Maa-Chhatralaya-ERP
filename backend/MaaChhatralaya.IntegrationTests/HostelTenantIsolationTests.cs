using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class HostelTenantIsolationTests
{
    private readonly PostgresFixture _fixture;

    public HostelTenantIsolationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Hostel_reads_are_scoped_to_the_current_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        var (hostelA, hostelB) = await SeedHostelsAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var clientA = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        using var clientB = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-b"]);

        var hostelsA = await clientA.GetFromJsonAsync<List<Hostel>>("/api/Hostel");
        var hostelsB = await clientB.GetFromJsonAsync<List<Hostel>>("/api/Hostel");

        Assert.Equal(hostelA, Assert.Single(hostelsA!).HostelId);
        Assert.Equal(hostelB, Assert.Single(hostelsB!).HostelId);
        Assert.Equal(HttpStatusCode.OK,
            (await clientA.GetAsync($"/api/Hostel/{hostelA}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientA.GetAsync($"/api/Hostel/{hostelB}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientA.GetAsync($"/api/Hostel/{long.MaxValue}")).StatusCode);
    }

    [Fact]
    public async Task Hostel_updates_and_deactivation_cannot_cross_tenants()
    {
        await _fixture.ResetAndSeedAsync();
        var (hostelA, hostelB) = await SeedHostelsAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var update = new
        {
            HostelName = "Updated hostel",
            HostelCode = "UPDATED",
            Address = "Updated address"
        };

        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PutAsJsonAsync($"/api/Hostel/{hostelB}", update)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PutAsJsonAsync($"/api/Hostel/{long.MaxValue}", update)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PatchAsync($"/api/Hostel/{hostelB}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PatchAsync($"/api/Hostel/{long.MaxValue}/deactivate", null)).StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/Hostel/{hostelA}", update)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelA}/deactivate", null)).StatusCode);

        await using var context = _fixture.CreateDbContext();
        var own = await context.Hostels.SingleAsync(hostel => hostel.HostelId == hostelA);
        var foreign = await context.Hostels
            .IgnoreQueryFilters()
            .SingleAsync(hostel => hostel.HostelId == hostelB);
        Assert.Equal("Updated hostel", own.HostelName);
        Assert.Equal("UPDATED", own.HostelCode);
        Assert.Equal("Updated address", own.Address);
        Assert.False(own.IsActive);
        Assert.Equal("Tenant B hostel", foreign.HostelName);
        Assert.Equal("B", foreign.HostelCode);
        Assert.Equal("Tenant B address", foreign.Address);
        Assert.True(foreign.IsActive);
    }

    [Fact]
    public async Task Super_admin_can_create_a_hostel_for_another_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var clientA = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        using var clientB = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-b"]);

        var response = await clientA.PostAsJsonAsync("/api/Hostel", new
        {
            TenantId = _fixture.Data.TenantB.TenantId,
            HostelName = "Platform created hostel",
            HostelCode = "PLATFORM",
            Address = "Tenant B address"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        var created = await context.Hostels
            .IgnoreQueryFilters()
            .SingleAsync(
            hostel => hostel.HostelCode == "PLATFORM");
        Assert.Equal(_fixture.Data.TenantB.TenantId, created.TenantId);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientA.GetAsync($"/api/Hostel/{created.HostelId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await clientB.GetAsync($"/api/Hostel/{created.HostelId}")).StatusCode);
    }

    [Fact]
    public async Task Hostel_repository_rejects_foreign_tenant_writes()
    {
        await _fixture.ResetAndSeedAsync();
        var (_, hostelB) = await SeedHostelsAsync();
        await using var context = _fixture.CreateDbContext();
        var repository = new HostelRepository(context);
        var foreign = await context.Hostels
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(
            hostel => hostel.HostelId == hostelB);
        foreign.HostelName = "Attempted cross-tenant update";

        Assert.False(await repository.UpdateAsync(
            foreign, _fixture.Data.TenantA.TenantId));
        Assert.False(await repository.DeactivateAsync(
            hostelB, _fixture.Data.TenantA.TenantId));

        var stored = await context.Hostels
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(
            hostel => hostel.HostelId == hostelB);
        Assert.Equal("Tenant B hostel", stored.HostelName);
        Assert.True(stored.IsActive);
    }

    private async Task<(long TenantA, long TenantB)> SeedHostelsAsync()
    {
        await using var context = _fixture.CreateDbContext();
        var hostelA = new Hostel
        {
            TenantId = _fixture.Data.TenantA.TenantId,
            HostelName = "Tenant A hostel",
            HostelCode = "A",
            Address = "Tenant A address",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var hostelB = new Hostel
        {
            TenantId = _fixture.Data.TenantB.TenantId,
            HostelName = "Tenant B hostel",
            HostelCode = "B",
            Address = "Tenant B address",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Hostels.AddRange(hostelA, hostelB);
        await context.SaveChangesAsync();
        return (hostelA.HostelId, hostelB.HostelId);
    }
}
