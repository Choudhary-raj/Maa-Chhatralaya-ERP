using System.Net;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class BedAllocationTenantIsolationTests
{
    private readonly PostgresFixture _fixture;

    public BedAllocationTenantIsolationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Tenant_cannot_allocate_using_foreign_student_or_bed()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var foreignStudentResponse = await client.PostAsync(
            $"/api/BedAllocation/allocate?studentId={_fixture.Data.StudentB.StudentId}&bedId={_fixture.Data.AvailableBedA.BedId}",
            content: null);
        var foreignBedResponse = await client.PostAsync(
            $"/api/BedAllocation/allocate?studentId={_fixture.Data.StudentA.StudentId}&bedId={_fixture.Data.BedB.BedId}",
            content: null);

        Assert.Equal(HttpStatusCode.NotFound, foreignStudentResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignBedResponse.StatusCode);

        await using var context = _fixture.CreateDbContext();
        Assert.Empty(await context.BedAllocations.ToListAsync());
        Assert.False(await context.Beds
            .Where(bed => bed.BedId == _fixture.Data.AvailableBedA.BedId)
            .Select(bed => bed.IsOccupied)
            .SingleAsync());
    }

    [Fact]
    public async Task Allocate_and_checkout_update_tenant_bed_state()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var allocationResponse = await client.PostAsync(
            $"/api/BedAllocation/allocate?studentId={_fixture.Data.StudentA.StudentId}&bedId={_fixture.Data.AvailableBedA.BedId}",
            content: null);
        Assert.Equal(HttpStatusCode.OK, allocationResponse.StatusCode);

        var checkoutResponse = await client.PostAsync(
            $"/api/BedAllocation/checkout?studentId={_fixture.Data.StudentA.StudentId}",
            content: null);
        Assert.Equal(HttpStatusCode.OK, checkoutResponse.StatusCode);

        await using var context = _fixture.CreateDbContext();
        var allocation = await context.BedAllocations.SingleAsync();
        var bed = await context.Beds.SingleAsync(
            item => item.BedId == _fixture.Data.AvailableBedA.BedId);

        Assert.False(allocation.IsActive);
        Assert.NotNull(allocation.ReleasedDate);
        Assert.False(bed.IsOccupied);
        Assert.Equal(_fixture.Data.TenantA.TenantId, allocation.TenantId);
    }
}
