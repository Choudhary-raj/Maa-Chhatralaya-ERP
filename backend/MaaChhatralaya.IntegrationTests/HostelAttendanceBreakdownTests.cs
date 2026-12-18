using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// The hostel breakdown lists every branch of one hostel (active or not) with its marked present, absent,
/// total and percentage, from the branch stored on each record only. Legacy records without a branch and
/// records of other hostels are not part of it.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class HostelAttendanceBreakdownTests(PostgresFixture fixture)
{
    private static readonly DateTime Day = new(2026, 6, 10, 0, 0, 0, DateTimeKind.Utc);
    private const string Instant = "2026-06-10T04:00:00Z";
    private long _nextStudent = 200_000;

    [Fact]
    public async Task Each_branch_and_the_combined_totals_follow_the_marked_record_rules()
    {
        await using var app = await StartAsync(Instant);
        var main = fixture.Data.StudentA.BranchId;
        var second = await AddBranchAsync(app.HostelId, "Second");
        var inactive = await AddBranchAsync(app.HostelId, "Retired", active: false);
        var empty = await AddBranchAsync(app.HostelId, "Empty");
        var elsewhere = await AddBranchAsync(await AddHostelAsync(), "Elsewhere");
        await SeedAsync(main, Day, present: 3, absent: 1);
        await SeedAsync(second, Day, present: 1, absent: 2);
        await SeedAsync(inactive, Day, present: 2, absent: 0);
        await SeedAsync(elsewhere, Day, present: 9, absent: 9);
        await SeedAsync(null, Day, present: 5, absent: 5);
        await SeedAsync(main, Day.AddDays(-1), present: 4, absent: 4);

        var data = await DataAsync(app.Client, $"/api/Attendance/analytics/hostel/{app.HostelId}");

        Assert.Equal(app.HostelId, data.GetProperty("hostelId").GetInt64());
        var branches = data.GetProperty("branches").EnumerateArray().ToList();
        Assert.Equal([main, second, inactive, empty], branches.Select(item => item.GetProperty("branchId").GetInt64()).ToList());
        AssertFigures(branches[0], 3, 1, 4, 75.00m);
        AssertFigures(branches[1], 1, 2, 3, 33.33m);
        AssertFigures(branches[2], 2, 0, 2, 100.00m);
        AssertFigures(branches[3], 0, 0, 0, null);
        Assert.False(branches[2].GetProperty("isActive").GetBoolean());
        Assert.Equal("Retired", branches[2].GetProperty("branchName").GetString());
        AssertFigures(data.GetProperty("combined"), 6, 3, 9, 66.67m);
        Assert.Equal("Marked Attendance Percentage",
            data.GetProperty("combined").GetProperty("markedAttendancePercentageLabel").GetString());
    }

    [Fact]
    public async Task A_period_with_no_marked_record_gives_zeros_and_null_percentages()
    {
        await using var app = await StartAsync(Instant);
        await AddBranchAsync(app.HostelId, "Second");
        await SeedAsync(null, Day, present: 3, absent: 3);

        var data = await DataAsync(app.Client, $"/api/Attendance/analytics/hostel/{app.HostelId}");

        Assert.All(data.GetProperty("branches").EnumerateArray(), item => AssertFigures(item, 0, 0, 0, null));
        AssertFigures(data.GetProperty("combined"), 0, 0, 0, null);
    }

    [Fact]
    public async Task Records_marked_before_a_transfer_stay_with_the_branch_they_were_marked_in()
    {
        await using var app = await StartAsync(Instant);
        var student = fixture.Data.StudentA;
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = student.StudentId, IsPresent = true, Remarks = "before" })).StatusCode);
        var destination = await AddTransferTargetAsync(student, app.HostelId);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PostAsJsonAsync(
            $"/api/students/{student.StudentId}/transfer", new { destinationBedId = destination.BedId })).StatusCode);
        await using var context = fixture.CreateDbContext();
        var newBranch = (await context.Students.IgnoreQueryFilters().SingleAsync(item => item.StudentId == student.StudentId)).BranchId;

        var data = await DataAsync(app.Client, $"/api/Attendance/analytics/hostel/{app.HostelId}");

        var branches = data.GetProperty("branches").EnumerateArray().ToDictionary(item => item.GetProperty("branchId").GetInt64());
        Assert.NotEqual(student.BranchId, newBranch);
        AssertFigures(branches[student.BranchId], 1, 0, 1, 100.00m);
        AssertFigures(branches[newBranch], 0, 0, 0, null);
        AssertFigures(data.GetProperty("combined"), 1, 0, 1, 100.00m);
    }

    [Fact]
    public async Task Today_and_the_period_follow_the_hostels_own_time_zone()
    {
        // 2026-06-10 12:00 UTC is 11 June in Auckland.
        await using var app = await StartAsync("2026-06-10T12:00:00Z", zone: "Pacific/Auckland");
        var main = fixture.Data.StudentA.BranchId;
        await SeedAsync(main, Day, present: 1, absent: 0);
        await SeedAsync(main, Day.AddDays(1), present: 2, absent: 2);

        var today = await DataAsync(app.Client, $"/api/Attendance/analytics/hostel/{app.HostelId}");
        var both = await DataAsync(app.Client,
            $"/api/Attendance/analytics/hostel/{app.HostelId}?fromDate=2026-06-10&toDate=2026-06-11");

        Assert.Equal("Pacific/Auckland", today.GetProperty("timeZone").GetString());
        Assert.Equal(Day.AddDays(1), today.GetProperty("fromDate").GetDateTime().ToUniversalTime());
        Assert.Equal(Day.AddDays(1), today.GetProperty("toDate").GetDateTime().ToUniversalTime());
        AssertFigures(today.GetProperty("combined"), 2, 2, 4, 50.00m);
        AssertFigures(both.GetProperty("combined"), 3, 2, 5, 60.00m);
    }

    [Fact]
    public async Task An_inactive_hostel_is_still_readable_for_history()
    {
        await using var app = await StartAsync(Instant);
        await SeedAsync(fixture.Data.StudentA.BranchId, Day, present: 1, absent: 1);
        await using (var context = fixture.CreateDbContext())
        {
            await context.Hostels.IgnoreQueryFilters().Where(item => item.HostelId == app.HostelId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
        }

        var data = await DataAsync(app.Client, $"/api/Attendance/analytics/hostel/{app.HostelId}");

        AssertFigures(data.GetProperty("combined"), 1, 1, 2, 50.00m);
    }

    [Fact]
    public async Task A_foreign_or_missing_hostel_is_not_found_and_other_tenants_records_never_count()
    {
        await using var app = await StartAsync(Instant);
        var foreignBranch = fixture.Data.StudentB.BranchId;
        var foreignHostel = await HostelOfAsync(foreignBranch);
        await SeedAsync(fixture.Data.StudentA.BranchId, Day, present: 1, absent: 0);
        await SeedAsync(foreignBranch, Day, present: 7, absent: 0, tenantId: fixture.Data.TenantB.TenantId);

        Assert.Equal(HttpStatusCode.NotFound,
            (await app.Client.GetAsync($"/api/Attendance/analytics/hostel/{foreignHostel}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await app.Client.GetAsync("/api/Attendance/analytics/hostel/987654")).StatusCode);
        AssertFigures((await DataAsync(app.Client, $"/api/Attendance/analytics/hostel/{app.HostelId}")).GetProperty("combined"),
            1, 0, 1, 100.00m);
        using var clientB = await ClientAsync(app, "superadmin-b");
        AssertFigures((await DataAsync(clientB, $"/api/Attendance/analytics/hostel/{foreignHostel}")).GetProperty("combined"),
            7, 0, 7, 100.00m);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientB.GetAsync($"/api/Attendance/analytics/hostel/{app.HostelId}")).StatusCode);
    }

    [Theory]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Existing_access_rules_apply_and_the_dates_are_validated(string username, HttpStatusCode expected)
    {
        await using var app = await StartAsync(Instant);
        using var client = await ClientAsync(app, username);
        var url = $"/api/Attendance/analytics/hostel/{app.HostelId}";

        Assert.Equal(expected, (await client.GetAsync(url)).StatusCode);
        if (expected == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{url}?fromDate=2026-06-10")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{url}?toDate=2026-06-10")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await client.GetAsync($"{url}?fromDate=2026-06-11&toDate=2026-06-10")).StatusCode);
        }
    }

    private static void AssertFigures(JsonElement data, int present, int absent, int total, decimal? percentage)
    {
        Assert.Equal(present, data.GetProperty("presentCount").GetInt32());
        Assert.Equal(absent, data.GetProperty("absentCount").GetInt32());
        Assert.Equal(total, data.GetProperty("totalMarked").GetInt32());
        var value = data.GetProperty("markedAttendancePercentage");
        if (percentage is null)
        {
            Assert.Equal(JsonValueKind.Null, value.ValueKind);
        }
        else
        {
            Assert.Equal(percentage.Value, value.GetDecimal());
        }
    }

    private static async Task<JsonElement> DataAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{(int)response.StatusCode} {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("data").Clone();
    }

    private async Task SeedAsync(long? branchId, DateTime date, int present, int absent, long? tenantId = null)
    {
        await using var context = fixture.CreateDbContext();
        for (var index = 0; index < present + absent; index++)
        {
            context.Attendances.Add(new Attendance
            {
                TenantId = tenantId ?? fixture.Data.TenantA.TenantId, StudentId = _nextStudent++, BranchId = branchId,
                IsPresent = index < present, AttendanceDate = date, CreatedAt = date
            });
        }
        await context.SaveChangesAsync();
    }

    private sealed class MutableClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed record App(ApiFactory Factory, WebApplicationFactory<Program> Configured, HttpClient Client, long HostelId)
        : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await Configured.DisposeAsync();
            Factory.Dispose();
        }
    }

    private async Task<App> StartAsync(string instant, string? zone = null)
    {
        await fixture.ResetAndSeedAsync();
        var hostelId = await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantB.TenantId, fixture.Data.StudentB.BranchId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentB.StudentId);
        if (zone is not null)
        {
            await using var context = fixture.CreateDbContext();
            await context.Hostels.IgnoreQueryFilters().Where(item => item.HostelId == hostelId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.TimeZone, zone));
        }
        var clock = new MutableClock { Now = DateTimeOffset.Parse(instant) };
        var factory = new ApiFactory(fixture.ConnectionString);
        var configured = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(clock);
        }));
        var app = new App(factory, configured, null!, hostelId);
        return app with { Client = await ClientAsync(app, "admin-a") };
    }

    private async Task<HttpClient> ClientAsync(App app, string username)
    {
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(app.Factory.Services, fixture.Data.Users[username]);
        var client = app.Configured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return client;
    }

    private async Task<long> AddHostelAsync()
    {
        await using var context = fixture.CreateDbContext();
        var hostel = new Hostel
        {
            TenantId = fixture.Data.TenantA.TenantId, HostelName = "Other hostel", HostelCode = $"OH{Guid.NewGuid():N}"[..10],
            Address = "x", IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Hostels.Add(hostel);
        await context.SaveChangesAsync();
        return hostel.HostelId;
    }

    private async Task<long> AddBranchAsync(long hostelId, string name, bool active = true)
    {
        await using var context = fixture.CreateDbContext();
        var branch = new Branch
        {
            TenantId = fixture.Data.TenantA.TenantId, HostelId = hostelId, BranchCode = $"HB{Guid.NewGuid():N}"[..10],
            BranchName = name, IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        if (!active)
        {
            await context.Branches.IgnoreQueryFilters().Where(item => item.BranchId == branch.BranchId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
        }
        return branch.BranchId;
    }

    private async Task<long> HostelOfAsync(long branchId)
    {
        await using var context = fixture.CreateDbContext();
        return (await context.Branches.IgnoreQueryFilters().SingleAsync(item => item.BranchId == branchId)).HostelId!.Value;
    }

    private async Task<Bed> AddTransferTargetAsync(Student student, long hostelId)
    {
        await using var context = fixture.CreateDbContext();
        context.BedAllocations.Add(new BedAllocation
        {
            TenantId = student.TenantId, StudentId = student.StudentId, BedId = fixture.Data.OccupiedBedA.BedId,
            AllocatedDate = DateTime.UtcNow.AddDays(-1), CreatedAt = DateTime.UtcNow.AddDays(-1), IsActive = true
        });
        var branch = new Branch
        {
            TenantId = student.TenantId, HostelId = hostelId, BranchCode = "HBTX", BranchName = "Transfer destination",
            IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        var room = new Room
        {
            TenantId = student.TenantId, BranchId = branch.BranchId, RoomNumber = "HBTX-1",
            Capacity = 2, IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Rooms.Add(room);
        await context.SaveChangesAsync();
        var bed = new Bed
        {
            TenantId = student.TenantId, RoomId = room.RoomId, BedNumber = "HBTX-B1", IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Beds.Add(bed);
        await context.SaveChangesAsync();
        return bed;
    }
}
