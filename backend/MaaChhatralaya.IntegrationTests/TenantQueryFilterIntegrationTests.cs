using Microsoft.EntityFrameworkCore;
using MaaChhatralaya.Domain.Entities;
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

    [Fact]
    public async Task Staff_queries_are_scoped_to_the_current_tenant()
    {
        await _fixture.ResetAndSeedAsync();

        var tenantAId = _fixture.Data.TenantA.TenantId;
        var tenantBId = _fixture.Data.TenantB.TenantId;

        await using (var tenantAContext =
                     _fixture.CreateDbContextForTenant(tenantAId))
        {
            tenantAContext.Staff.Add(new Staff
            {
                TenantId = tenantAId,
                EmployeeCode = "MCH-EMP-000001",
                FullName = "Staff A",
                CreatedAt = DateTime.UtcNow
            });
            await tenantAContext.SaveChangesAsync();
        }

        await using (var tenantBContext =
                     _fixture.CreateDbContextForTenant(tenantBId))
        {
            tenantBContext.Staff.Add(new Staff
            {
                TenantId = tenantBId,
                EmployeeCode = "OTHER-EMP-000001",
                FullName = "Staff B",
                CreatedAt = DateTime.UtcNow
            });
            await tenantBContext.SaveChangesAsync();
        }

        await using var verifyTenantA =
            _fixture.CreateDbContextForTenant(tenantAId);
        await using var verifyTenantB =
            _fixture.CreateDbContextForTenant(tenantBId);
        await using var noTenantContext =
            _fixture.CreateDbContextForTenant(0);

        Assert.Equal("MCH-EMP-000001",
            (await verifyTenantA.Staff.SingleAsync()).EmployeeCode);
        Assert.Equal("OTHER-EMP-000001",
            (await verifyTenantB.Staff.SingleAsync()).EmployeeCode);
        Assert.Empty(await noTenantContext.Staff.ToListAsync());
    }
}
