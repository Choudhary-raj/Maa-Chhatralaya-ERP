using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class FeeStructureTenantIsolationTests
{
    private readonly PostgresFixture _fixture;

    public FeeStructureTenantIsolationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Each_tenant_lists_only_its_fee_structures()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var tenantAClient =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);
        using var tenantBClient =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-b"]);

        var tenantAResponse =
            await tenantAClient.GetAsync("/api/FeeStructure");
        var tenantBResponse =
            await tenantBClient.GetAsync("/api/FeeStructure");

        Assert.Equal(HttpStatusCode.OK, tenantAResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, tenantBResponse.StatusCode);

        var tenantAIds =
            await ReadTenantIdsAsync(tenantAResponse);
        var tenantBIds =
            await ReadTenantIdsAsync(tenantBResponse);

        Assert.Equal(
            new[] { _fixture.Data.TenantA.TenantId },
            tenantAIds);
        Assert.Equal(
            new[] { _fixture.Data.TenantB.TenantId },
            tenantBIds);
    }

    [Fact]
    public async Task Tenant_cannot_read_or_modify_another_tenants_structure()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);
        var foreignId = _fixture.Data.FeeStructureB.Id;

        var getResponse =
            await client.GetAsync($"/api/FeeStructure/{foreignId}");
        var updateResponse = await client.PutAsJsonAsync(
            $"/api/FeeStructure/{foreignId}",
            new
            {
                Name = "Cross tenant update",
                HostelFee = 1m,
                MessFee = 1m,
                SecurityFee = 1m
            });
        var deactivateResponse =
            await client.PatchAsync(
                $"/api/FeeStructure/{foreignId}/deactivate",
                content: null);

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deactivateResponse.StatusCode);
    }

    [Fact]
    public async Task Created_structure_uses_authenticated_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var response = await client.PostAsJsonAsync(
            "/api/FeeStructure",
            new
            {
                Name = "Tenant A created",
                HostelFee = 100m,
                MessFee = 25m,
                SecurityFee = 10m,
                TenantId = _fixture.Data.TenantB.TenantId
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using var context = _fixture.CreateDbContext();
        var created = await context.FeeStructures
            .SingleAsync(item => item.Name == "Tenant A created");

        Assert.Equal(_fixture.Data.TenantA.TenantId, created.TenantId);
    }

    private static async Task<long[]> ReadTenantIdsAsync(
        HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        return document.RootElement
            .GetProperty("data")
            .EnumerateArray()
            .Select(item => item.GetProperty("tenantId").GetInt64())
            .Distinct()
            .ToArray();
    }
}
