using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class TenantQueryFilterIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public TenantQueryFilterIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Business_entities_are_scoped_and_missing_context_fails_closed()
    {
        await _fixture.ResetAndSeedAsync();

        await using var tenantAContext =
            _fixture.CreateDbContextForTenant(_fixture.Data.TenantA.TenantId);
        await using var tenantBContext =
            _fixture.CreateDbContextForTenant(_fixture.Data.TenantB.TenantId);
        await using var noTenantContext =
            _fixture.CreateDbContextForTenant(0);

        Assert.Equal(1, await tenantAContext.Branches.CountAsync());
        Assert.Equal(1, await tenantBContext.Branches.CountAsync());
        Assert.Empty(await noTenantContext.Branches.ToListAsync());
        Assert.Equal(1, await tenantAContext.Students.CountAsync());
        Assert.Equal(1, await tenantBContext.Students.CountAsync());

        Assert.Equal(2, await noTenantContext.Tenants.CountAsync());
        Assert.Equal(6, await noTenantContext.Users.CountAsync());
        Assert.Equal(5, await noTenantContext.SystemRoles.CountAsync());
    }
}
