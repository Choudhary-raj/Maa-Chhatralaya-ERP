using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// A new admission needs an active Room of the chosen Branch and an active Bed of that Room, like a
/// transfer destination. Bed allocation stays a separate operation, so admission neither requires a
/// free Bed nor occupies one. Existing students are never touched.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class StudentAdmissionRoomBedTests(PostgresFixture fixture)
{
    private const string Name = "Room bed rule student";

    [Fact]
    public async Task An_active_room_and_bed_admit_the_student_without_allocating_the_bed()
    {
        using var factory = await StartAsync();
        var bedId = fixture.Data.AvailableBedA.BedId;
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var allocationsBefore = await AllocationCountAsync();

        var response = await client.PostAsJsonAsync("/api/Student", Request(bedId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = fixture.CreateDbContext();
        var student = await context.Students.SingleAsync(item => item.FullName == Name);
        Assert.Equal(bedId, student.BedId);
        Assert.False((await context.Beds.SingleAsync(item => item.BedId == bedId)).IsOccupied);
        Assert.Equal(allocationsBefore, await AllocationCountAsync());
    }

    [Fact]
    public async Task An_occupied_bed_is_still_accepted_because_allocation_is_a_separate_step()
    {
        // Pins the approved flow: availability is checked when the bed is allocated, not at admission.
        using var factory = await StartAsync();
        var own = fixture.Data.StudentA;
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Student", Request(own.BedId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("room-inactive")]
    [InlineData("bed-inactive")]
    public async Task An_inactive_room_or_bed_is_refused_without_side_effects(string state)
    {
        using var factory = await StartAsync();
        var own = fixture.Data.StudentA;
        var bedId = fixture.Data.AvailableBedA.BedId;
        await using (var context = fixture.CreateDbContext())
        {
            if (state == "room-inactive")
            {
                await context.Rooms.Where(item => item.RoomId == own.RoomId)
                    .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
            }
            else
            {
                await context.Beds.Where(item => item.BedId == bedId)
                    .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
            }
        }
        var before = await StateAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Student", Request(bedId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("BUSINESS_RULE", error.GetProperty("ErrorCode").GetString());
        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.Students.AnyAsync(item => item.FullName == Name));
        Assert.Equal(0, (await verify.NumberSeries.SingleAsync(series => series.IdentifierType == IdentifierType.Student)).LastNumber);
        Assert.False(await verify.AuditLogs.AnyAsync(item => item.ModuleName == "Student" && item.ActionName == "Create"));
        Assert.Equal(before, await StateAsync());
    }

    [Fact]
    public async Task Existing_students_in_an_inactive_room_or_bed_are_preserved()
    {
        using var factory = await StartAsync();
        var own = fixture.Data.StudentA;
        await using (var context = fixture.CreateDbContext())
        {
            await context.Rooms.Where(item => item.RoomId == own.RoomId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
            await context.Beds.Where(item => item.BedId == own.BedId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
        }
        var before = await StateAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync("/api/Student", Request(fixture.Data.AvailableBedA.BedId))).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/Student/{own.StudentId}")).StatusCode);
        Assert.Equal(before, await StateAsync());
    }

    [Theory]
    [InlineData("room")]
    [InlineData("bed")]
    public async Task A_valid_room_or_bed_of_another_tenant_stays_not_found(string reference)
    {
        using var factory = await StartAsync();
        var own = fixture.Data.StudentA;
        var foreign = fixture.Data.StudentB;
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantB.TenantId, foreign.BranchId);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Student", new
        {
            BranchId = own.BranchId,
            RoomId = reference == "room" ? foreign.RoomId : own.RoomId,
            BedId = reference == "bed" ? foreign.BedId : fixture.Data.AvailableBedA.BedId,
            FullName = Name, MobileNumber = "9000000012", Email = "room-bed@integration.test", Address = "x"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.Students.AnyAsync(item => item.FullName == Name));
    }

    private async Task<ApiFactory> StartAsync()
    {
        await fixture.ResetAndSeedAsync();
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
        await fixture.ProvisionStudentSeriesAsync(fixture.Data.TenantA.TenantId);
        return new ApiFactory(fixture.ConnectionString);
    }

    private async Task<int> AllocationCountAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.BedAllocations.IgnoreQueryFilters().CountAsync();
    }

    private async Task<List<string>> StateAsync()
    {
        await using var context = fixture.CreateDbContext();
        var students = await context.Students.IgnoreQueryFilters().OrderBy(item => item.StudentId)
            .Select(item => $"S{item.StudentId}|{item.BranchId}|{item.RoomId}|{item.BedId}|{item.StudentCode}|{item.IsActive}").ToListAsync();
        var beds = await context.Beds.IgnoreQueryFilters().OrderBy(item => item.BedId)
            .Select(item => $"B{item.BedId}|{item.IsOccupied}|{item.IsActive}").ToListAsync();
        return students.Concat(beds).ToList();
    }

    private object Request(long bedId) => new
    {
        BranchId = fixture.Data.StudentA.BranchId, RoomId = fixture.Data.StudentA.RoomId, BedId = bedId,
        FullName = Name, MobileNumber = "9000000012", Email = "room-bed@integration.test", Address = "x"
    };
}
