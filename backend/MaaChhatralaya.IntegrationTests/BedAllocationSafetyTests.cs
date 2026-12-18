using System.Net;
using System.Text.Json;
using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Allocation must never leave a bed with two active allocations or a student with two beds, however
/// requests interleave, and occupancy must always agree with the active allocations. Released
/// allocations are history and are never rewritten. These complement the gated races in
/// <see cref="BedAllocationConcurrencyTests"/>.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class BedAllocationSafetyTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Many_students_racing_for_one_bed_produce_exactly_one_allocation()
    {
        await fixture.ResetAndSeedAsync();
        var students = await AddStudentsAsync(7);
        var bedId = fixture.Data.AvailableBedA.BedId;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var results = await Task.WhenAll(students.Append(fixture.Data.StudentA.StudentId)
            .Select(id => AllocateAsync(client, id, bedId)));

        Assert.Single(results, code => code == HttpStatusCode.OK);
        Assert.Equal(7, results.Count(code => code == HttpStatusCode.Conflict));
        await AssertConsistentAsync(bedId);
    }

    [Fact]
    public async Task One_student_racing_for_many_beds_gets_exactly_one_bed()
    {
        await fixture.ResetAndSeedAsync();
        var beds = await AddBedsAsync(5);
        var studentId = fixture.Data.StudentA.StudentId;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var results = await Task.WhenAll(beds.Append(fixture.Data.AvailableBedA.BedId)
            .Select(id => AllocateAsync(client, studentId, id)));

        Assert.Single(results, code => code == HttpStatusCode.OK);
        Assert.Equal(5, results.Count(code => code == HttpStatusCode.Conflict));
        await AssertConsistentAsync(beds.Append(fixture.Data.AvailableBedA.BedId).ToArray());
    }

    [Fact]
    public async Task Allocation_and_checkout_racing_on_one_bed_always_leave_a_consistent_state()
    {
        await fixture.ResetAndSeedAsync();
        var others = await AddStudentsAsync(2);
        var holder = fixture.Data.StudentA.StudentId;
        var bedId = fixture.Data.AvailableBedA.BedId;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        Assert.Equal(HttpStatusCode.OK, await AllocateAsync(client, holder, bedId));

        for (var round = 0; round < 6; round++)
        {
            var results = await Task.WhenAll(
                CheckoutAsync(client, holder),
                AllocateAsync(client, others[0], bedId),
                AllocateAsync(client, others[1], bedId),
                CheckoutAsync(client, others[0]));

            var allowed = new[] { HttpStatusCode.OK, HttpStatusCode.Conflict, HttpStatusCode.NotFound };
            Assert.All(results, code => Assert.Contains(code, allowed));
            await AssertConsistentAsync(bedId);
            // Reset to a known holder for the next round: free whoever holds the bed, then allocate.
            foreach (var id in new[] { holder, others[0], others[1] })
            {
                await CheckoutAsync(client, id);
            }
            Assert.Equal(HttpStatusCode.OK, await AllocateAsync(client, holder, bedId));
        }
    }

    [Theory]
    [InlineData("bed-inactive")]
    [InlineData("room-inactive")]
    public async Task An_inactive_bed_or_room_is_refused_without_changes(string state)
    {
        await fixture.ResetAndSeedAsync();
        var bedId = fixture.Data.AvailableBedA.BedId;
        await using (var context = fixture.CreateDbContext())
        {
            if (state == "bed-inactive")
            {
                await context.Beds.Where(item => item.BedId == bedId)
                    .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
            }
            else
            {
                await context.Rooms.Where(item => item.RoomId == fixture.Data.StudentA.RoomId)
                    .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
            }
        }
        var before = await StateAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.Conflict, await AllocateAsync(client, fixture.Data.StudentA.StudentId, bedId));

        Assert.Equal(before, await StateAsync());
    }

    [Fact]
    public async Task A_bed_or_student_of_another_tenant_is_not_found_and_nothing_changes()
    {
        await fixture.ResetAndSeedAsync();
        var before = await StateAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var clientA = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.NotFound,
            await AllocateAsync(clientA, fixture.Data.StudentA.StudentId, fixture.Data.StudentB.BedId));
        Assert.Equal(HttpStatusCode.NotFound,
            await AllocateAsync(clientA, fixture.Data.StudentB.StudentId, fixture.Data.AvailableBedA.BedId));
        Assert.Equal(HttpStatusCode.NotFound, await CheckoutAsync(clientA, fixture.Data.StudentB.StudentId));

        Assert.Equal(before, await StateAsync());
    }

    [Fact]
    public async Task Later_allocations_never_rewrite_released_history()
    {
        await fixture.ResetAndSeedAsync();
        var other = (await AddStudentsAsync(1))[0];
        var bedId = fixture.Data.AvailableBedA.BedId;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        Assert.Equal(HttpStatusCode.OK, await AllocateAsync(client, fixture.Data.StudentA.StudentId, bedId));
        Assert.Equal(HttpStatusCode.OK, await CheckoutAsync(client, fixture.Data.StudentA.StudentId));
        var released = await HistoryAsync();

        Assert.Equal(HttpStatusCode.OK, await AllocateAsync(client, other, bedId));
        Assert.Equal(HttpStatusCode.OK, await CheckoutAsync(client, other));
        Assert.Equal(HttpStatusCode.OK, await AllocateAsync(client, fixture.Data.StudentA.StudentId, bedId));

        var after = await HistoryAsync();
        Assert.Equal(released, after.Take(released.Count).ToList());
        Assert.Equal(3, after.Count);
        await AssertConsistentAsync(bedId);
    }

    private async Task AssertConsistentAsync(params long[] bedIds)
    {
        await using var context = fixture.CreateDbContext();
        var active = await context.BedAllocations.IgnoreQueryFilters().Where(item => item.IsActive).ToListAsync();
        Assert.Equal(active.Count, active.Select(item => item.BedId).Distinct().Count());
        Assert.Equal(active.Count, active.Select(item => item.StudentId).Distinct().Count());
        Assert.All(await context.Allocations(bedIds), pair =>
            Assert.Equal(active.Any(item => item.BedId == pair.BedId), pair.IsOccupied));
        Assert.All(await context.BedAllocations.IgnoreQueryFilters().Where(item => !item.IsActive).ToListAsync(),
            item => Assert.NotNull(item.ReleasedDate));
        Assert.All(active, item => Assert.Null(item.ReleasedDate));
    }

    private async Task<List<string>> HistoryAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.BedAllocations.IgnoreQueryFilters().OrderBy(item => item.AllocationId)
            .Select(item => $"{item.AllocationId}|{item.StudentId}|{item.BedId}|{item.AllocatedDate:O}|{item.ReleasedDate:O}|{item.IsActive}")
            .ToListAsync();
    }

    private async Task<List<string>> StateAsync()
    {
        await using var context = fixture.CreateDbContext();
        var allocations = await HistoryAsync();
        var beds = await context.Beds.IgnoreQueryFilters().OrderBy(item => item.BedId)
            .Select(item => $"B{item.BedId}|{item.IsOccupied}|{item.IsActive}").ToListAsync();
        return allocations.Concat(beds).ToList();
    }

    private async Task<long[]> AddStudentsAsync(int count)
    {
        await using var context = fixture.CreateDbContext();
        var source = fixture.Data.StudentA;
        var students = Enumerable.Range(1, count).Select(index => new Student
        {
            TenantId = source.TenantId, StudentCode = $"SAFE-STU-{index:000}", BranchId = source.BranchId,
            RoomId = source.RoomId, BedId = source.BedId, FullName = $"Safety student {index}",
            MobileNumber = $"90000001{index:00}", Email = $"safety{index}@integration.test",
            Address = "Integration test address", IsActive = true, CreatedAt = DateTime.UtcNow
        }).ToList();
        context.Students.AddRange(students);
        await context.SaveChangesAsync();
        return students.Select(item => item.StudentId).ToArray();
    }

    private async Task<long[]> AddBedsAsync(int count)
    {
        await using var context = fixture.CreateDbContext();
        var beds = Enumerable.Range(1, count).Select(index => new Bed
        {
            TenantId = fixture.Data.StudentA.TenantId, RoomId = fixture.Data.StudentA.RoomId,
            BedNumber = $"Safety bed {index}", IsActive = true, CreatedAt = DateTime.UtcNow
        }).ToList();
        context.Beds.AddRange(beds);
        await context.SaveChangesAsync();
        return beds.Select(item => item.BedId).ToArray();
    }

    private static async Task<HttpStatusCode> AllocateAsync(HttpClient client, long studentId, long bedId)
    {
        using var response = await client.PostAsync(
            $"/api/BedAllocation/allocate?studentId={studentId}&bedId={bedId}", null);
        return response.StatusCode;
    }

    private static async Task<HttpStatusCode> CheckoutAsync(HttpClient client, long studentId)
    {
        using var response = await client.PostAsync($"/api/BedAllocation/checkout?studentId={studentId}", null);
        return response.StatusCode;
    }
}

internal static class AllocationQueries
{
    public static async Task<List<(long BedId, bool IsOccupied)>> Allocations(
        this MaaChhatralaya.Persistence.Contexts.HostelDbContext context, long[] bedIds)
    {
        var rows = await context.Beds.IgnoreQueryFilters().Where(item => bedIds.Contains(item.BedId))
            .Select(item => new { item.BedId, item.IsOccupied }).ToListAsync();
        return rows.Select(item => (item.BedId, item.IsOccupied)).ToList();
    }
}
