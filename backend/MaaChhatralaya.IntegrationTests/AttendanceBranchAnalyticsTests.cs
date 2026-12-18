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
/// Branch-wise analytics count only the records marked with the stored branch: present, absent, total
/// marked, and "Marked Attendance Percentage" = present / total marked (null when nothing is marked).
/// Legacy records without a branch and never-marked students are not part of them, and the unfiltered
/// analytics are unchanged.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class AttendanceBranchAnalyticsTests(PostgresFixture fixture)
{
    private static readonly DateTime Day = new(2026, 6, 10, 0, 0, 0, DateTimeKind.Utc);
    private const string Instant = "2026-06-10T04:00:00Z";

    [Fact]
    public async Task Counts_and_marked_percentage_are_per_branch_and_exclude_legacy_records()
    {
        await using var app = await StartAsync(Instant);
        var a = fixture.Data.StudentA.BranchId;
        var b = await AddBranchAsync();
        await SeedAsync(a, Day, present: 3, absent: 1);
        await SeedAsync(b, Day, present: 1, absent: 2);
        await SeedAsync(null, Day, present: 5, absent: 5);

        var summaryA = await DataAsync(app.Client, $"/api/Attendance/analytics/summary?branchId={a}");
        var summaryB = await DataAsync(app.Client, $"/api/Attendance/analytics/summary?branchId={b}");
        var rangeA = await DataAsync(app.Client, $"/api/Attendance/analytics/range?fromDate=2026-06-09&toDate=2026-06-11&branchId={a}");
        var rangeB = await DataAsync(app.Client, $"/api/Attendance/analytics/range?fromDate=2026-06-09&toDate=2026-06-11&branchId={b}");
        var monthlyA = await DataAsync(app.Client, $"/api/Attendance/analytics/monthly?month=6&year=2026&branchId={a}");

        AssertFigures(summaryA, a, present: 3, absent: 1, total: 4, percentage: 75.00m);
        AssertFigures(summaryB, b, present: 1, absent: 2, total: 3, percentage: 33.33m);
        AssertFigures(rangeA, a, present: 3, absent: 1, total: 4, percentage: 75.00m);
        AssertFigures(rangeB, b, present: 1, absent: 2, total: 3, percentage: 33.33m);
        var day = Assert.Single(monthlyA.EnumerateArray());
        AssertFigures(day, a, present: 3, absent: 1, total: 4, percentage: 75.00m);
        Assert.Equal("Marked Attendance Percentage",
            summaryA.GetProperty("markedAttendancePercentageLabel").GetString());
    }

    [Fact]
    public async Task No_marked_record_gives_zero_counts_and_a_null_percentage()
    {
        await using var app = await StartAsync(Instant);
        var empty = await AddBranchAsync();
        var legacyOnly = await AddBranchAsync();
        await SeedAsync(null, Day, present: 2, absent: 2);

        foreach (var branch in new[] { empty, legacyOnly })
        {
            AssertFigures(await DataAsync(app.Client, $"/api/Attendance/analytics/summary?branchId={branch}"),
                branch, 0, 0, 0, null);
            AssertFigures(await DataAsync(app.Client,
                $"/api/Attendance/analytics/range?fromDate=2026-06-01&toDate=2026-06-30&branchId={branch}"),
                branch, 0, 0, 0, null);
            Assert.Empty((await DataAsync(app.Client,
                $"/api/Attendance/analytics/monthly?month=6&year=2026&branchId={branch}")).EnumerateArray());
        }
    }

    [Fact]
    public async Task Records_marked_before_a_transfer_stay_in_the_original_branch_analytics()
    {
        await using var app = await StartAsync(Instant);
        var student = fixture.Data.StudentA;
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = student.StudentId, IsPresent = true, Remarks = "before" })).StatusCode);
        var destination = await AddTransferTargetAsync(student);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PostAsJsonAsync(
            $"/api/students/{student.StudentId}/transfer", new { destinationBedId = destination.BedId })).StatusCode);
        await using var context = fixture.CreateDbContext();
        var newBranch = (await context.Students.IgnoreQueryFilters().SingleAsync(item => item.StudentId == student.StudentId)).BranchId;
        // Today's figures need the branch's hostel time zone, so link the destination branch to one.
        await fixture.LinkBranchToHostelAsync(student.TenantId, newBranch);

        AssertFigures(await DataAsync(app.Client, $"/api/Attendance/analytics/summary?branchId={student.BranchId}"),
            student.BranchId, 1, 0, 1, 100.00m);
        AssertFigures(await DataAsync(app.Client, $"/api/Attendance/analytics/summary?branchId={newBranch}"),
            newBranch, 0, 0, 0, null);
    }

    [Fact]
    public async Task Today_uses_the_selected_branchs_hostel_time_zone()
    {
        // 2026-06-10 12:00 UTC is still 10 June in Kolkata and already 11 June in Auckland.
        await using var app = await StartAsync("2026-06-10T12:00:00Z");
        var kolkata = fixture.Data.StudentA.BranchId;
        var auckland = await AddBranchAsync(zone: "Pacific/Auckland");
        foreach (var branch in new[] { kolkata, auckland })
        {
            await SeedAsync(branch, Day, present: 1, absent: 0);
            await SeedAsync(branch, Day.AddDays(1), present: 2, absent: 1);
        }

        var inKolkata = await DataAsync(app.Client, $"/api/Attendance/analytics/summary?branchId={kolkata}");
        var inAuckland = await DataAsync(app.Client, $"/api/Attendance/analytics/summary?branchId={auckland}");

        Assert.Equal(Day, inKolkata.GetProperty("date").GetDateTime().ToUniversalTime());
        AssertFigures(inKolkata, kolkata, 1, 0, 1, 100.00m);
        Assert.Equal(Day.AddDays(1), inAuckland.GetProperty("date").GetDateTime().ToUniversalTime());
        AssertFigures(inAuckland, auckland, 2, 1, 3, 66.67m);
        // The monthly default month and year follow the same local date.
        var monthly = await DataAsync(app.Client, $"/api/Attendance/analytics/monthly?branchId={auckland}");
        Assert.Equal(2, monthly.GetArrayLength());
    }

    [Fact]
    public async Task A_foreign_or_missing_branch_is_not_found_and_other_tenants_records_never_count()
    {
        await using var app = await StartAsync(Instant);
        var own = fixture.Data.StudentA.BranchId;
        var foreign = fixture.Data.StudentB.BranchId;
        await SeedAsync(own, Day, present: 1, absent: 1);
        await SeedAsync(foreign, Day, present: 4, absent: 0, tenantId: fixture.Data.TenantB.TenantId);

        foreach (var branch in new[] { foreign, 987_654L })
        {
            foreach (var url in new[]
            {
                $"/api/Attendance/analytics/summary?branchId={branch}",
                $"/api/Attendance/analytics/range?fromDate=2026-06-01&toDate=2026-06-30&branchId={branch}",
                $"/api/Attendance/analytics/monthly?month=6&year=2026&branchId={branch}"
            })
            {
                Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync(url)).StatusCode);
            }
        }
        AssertFigures(await DataAsync(app.Client, $"/api/Attendance/analytics/summary?branchId={own}"),
            own, 1, 1, 2, 50.00m);
        using var clientB = await ClientAsync(app, "superadmin-b");
        AssertFigures(await DataAsync(clientB, $"/api/Attendance/analytics/summary?branchId={foreign}"),
            foreign, 4, 0, 4, 100.00m);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientB.GetAsync($"/api/Attendance/analytics/summary?branchId={own}")).StatusCode);
    }

    [Fact]
    public async Task An_inactive_branch_keeps_its_history()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        await SeedAsync(branch, Day, present: 1, absent: 1);
        await using (var context = fixture.CreateDbContext())
        {
            await context.Branches.IgnoreQueryFilters().Where(item => item.BranchId == branch)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
        }

        AssertFigures(await DataAsync(app.Client, $"/api/Attendance/analytics/summary?branchId={branch}"),
            branch, 1, 1, 2, 50.00m);
    }

    [Fact]
    public async Task A_branch_without_a_hostel_rejects_implicit_current_date_requests()
    {
        await using var app = await StartAsync("2026-06-10T12:00:00Z");
        var unlinked = await AddBranchAsync(linkHostel: false);
        await SeedAsync(unlinked, Day, present: 2, absent: 1);

        foreach (var url in new[]
        {
            $"/api/Attendance/analytics/summary?branchId={unlinked}",
            $"/api/Attendance/analytics/monthly?branchId={unlinked}",
            $"/api/Attendance/analytics/monthly?month=6&branchId={unlinked}",
            $"/api/Attendance/analytics/monthly?year=2026&branchId={unlinked}"
        })
        {
            using var response = await app.Client.GetAsync(url);
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var error = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("BUSINESS_RULE", error.GetProperty("ErrorCode").GetString());
            Assert.Contains("not linked to a hostel", error.GetProperty("Message").GetString());
        }
    }

    [Fact]
    public async Task A_branch_without_a_hostel_still_allows_explicitly_dated_history()
    {
        await using var app = await StartAsync("2026-06-10T12:00:00Z");
        var unlinked = await AddBranchAsync(linkHostel: false);
        await SeedAsync(unlinked, Day, present: 2, absent: 1);
        await SeedAsync(null, Day, present: 3, absent: 3);

        AssertFigures(await DataAsync(app.Client,
            $"/api/Attendance/analytics/range?fromDate=2026-06-01&toDate=2026-06-30&branchId={unlinked}"),
            unlinked, 2, 1, 3, 66.67m);
        var monthly = await DataAsync(app.Client,
            $"/api/Attendance/analytics/monthly?month=6&year=2026&branchId={unlinked}");
        AssertFigures(Assert.Single(monthly.EnumerateArray()), unlinked, 2, 1, 3, 66.67m);
    }

    [Fact]
    public async Task An_inactive_hostel_keeps_its_time_zone_for_the_branchs_current_date()
    {
        await using var app = await StartAsync("2026-06-10T12:00:00Z");
        var branch = await AddBranchAsync(zone: "Pacific/Auckland");
        await using (var context = fixture.CreateDbContext())
        {
            var hostelId = (await context.Branches.IgnoreQueryFilters().SingleAsync(item => item.BranchId == branch)).HostelId;
            await context.Hostels.IgnoreQueryFilters().Where(item => item.HostelId == hostelId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
        }
        await SeedAsync(branch, Day.AddDays(1), present: 1, absent: 0);

        var summary = await DataAsync(app.Client, $"/api/Attendance/analytics/summary?branchId={branch}");

        Assert.Equal(Day.AddDays(1), summary.GetProperty("date").GetDateTime().ToUniversalTime());
        AssertFigures(summary, branch, 1, 0, 1, 100.00m);
    }

    [Fact]
    public async Task Tenant_wide_analytics_ignore_branches_without_a_hostel_and_foreign_branches_stay_not_found()
    {
        await using var app = await StartAsync("2026-06-10T12:00:00Z");
        await AddBranchAsync(linkHostel: false);

        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync("/api/Attendance/analytics/summary")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync("/api/Attendance/analytics/monthly")).StatusCode);
        // A branch of another tenant is not found, never reported as unlinked.
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync(
            $"/api/Attendance/analytics/summary?branchId={fixture.Data.StudentB.BranchId}")).StatusCode);
    }

    [Fact]
    public async Task Unfiltered_analytics_keep_their_shape_and_values()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        // The tenant has one student: present today, plus an absent record of an earlier day without a branch.
        await SeedAsync(branch, Day, present: 1, absent: 0, studentIds: [fixture.Data.StudentA.StudentId]);
        await SeedAsync(null, Day.AddDays(-1), present: 0, absent: 1, studentIds: [fixture.Data.StudentA.StudentId]);

        var summary = await DataAsync(app.Client, "/api/Attendance/analytics/summary");
        var range = await DataAsync(app.Client, "/api/Attendance/analytics/range?fromDate=2026-06-09&toDate=2026-06-10");
        var monthly = await DataAsync(app.Client, "/api/Attendance/analytics/monthly?month=6&year=2026");

        Assert.Equal(1, summary.GetProperty("totalStudents").GetInt32());
        Assert.Equal(1, summary.GetProperty("presentToday").GetInt32());
        Assert.Equal(0, summary.GetProperty("absentToday").GetInt32());
        Assert.Equal(100.00m, summary.GetProperty("attendancePercentage").GetDecimal());
        Assert.False(summary.TryGetProperty("branchId", out _));
        Assert.Equal(50.00m, range.GetProperty("averageAttendancePercentage").GetDecimal());
        Assert.Equal(100.00m, range.GetProperty("highestAttendancePercentage").GetDecimal());
        Assert.Equal(0.00m, range.GetProperty("lowestAttendancePercentage").GetDecimal());
        Assert.Equal(2, monthly.GetArrayLength());
        Assert.True(monthly[0].TryGetProperty("attendancePercentage", out _));
    }

    [Theory]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Existing_access_rules_apply_and_an_invalid_range_is_still_rejected(
        string username, HttpStatusCode expected)
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        using var client = await ClientAsync(app, username);

        foreach (var url in new[]
        {
            $"/api/Attendance/analytics/summary?branchId={branch}",
            $"/api/Attendance/analytics/range?fromDate=2026-06-01&toDate=2026-06-30&branchId={branch}",
            $"/api/Attendance/analytics/monthly?month=6&year=2026&branchId={branch}"
        })
        {
            Assert.Equal(expected, (await client.GetAsync(url)).StatusCode);
        }
        if (expected == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(
                $"/api/Attendance/analytics/range?fromDate=2026-06-30&toDate=2026-06-01&branchId={branch}")).StatusCode);
        }
    }

    private static void AssertFigures(
        JsonElement data, long branchId, int present, int absent, int total, decimal? percentage)
    {
        Assert.Equal(branchId, data.GetProperty("branchId").GetInt64());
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

    private long _nextStudent = 100_000;

    /// <summary>Inserts marked records for distinct students (one record per student per day).</summary>
    private async Task SeedAsync(
        long? branchId, DateTime date, int present, int absent, long? tenantId = null, long[]? studentIds = null)
    {
        await using var context = fixture.CreateDbContext();
        var tenant = tenantId ?? fixture.Data.TenantA.TenantId;
        var count = studentIds?.Length ?? present + absent;
        for (var index = 0; index < count; index++)
        {
            context.Attendances.Add(new Attendance
            {
                TenantId = tenant, StudentId = studentIds?[index] ?? _nextStudent++, BranchId = branchId,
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

    private sealed record App(ApiFactory Factory, WebApplicationFactory<Program> Configured, HttpClient Client)
        : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await Configured.DisposeAsync();
            Factory.Dispose();
        }
    }

    private async Task<HttpClient> ClientAsync(App app, string username)
    {
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(app.Factory.Services, fixture.Data.Users[username]);
        var client = app.Configured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return client;
    }

    private async Task<App> StartAsync(string instant)
    {
        await fixture.ResetAndSeedAsync();
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantB.TenantId, fixture.Data.StudentB.BranchId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentB.StudentId);
        var clock = new MutableClock { Now = DateTimeOffset.Parse(instant) };
        var factory = new ApiFactory(fixture.ConnectionString);
        var configured = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(clock);
        }));
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(factory.Services, fixture.Data.Users["admin-a"]);
        var client = configured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return new App(factory, configured, client);
    }

    private async Task<long> AddBranchAsync(string? zone = null, bool linkHostel = true)
    {
        await using var context = fixture.CreateDbContext();
        var branch = new Branch
        {
            TenantId = fixture.Data.TenantA.TenantId, BranchCode = $"AN{Guid.NewGuid():N}"[..10],
            BranchName = "Analytics branch", IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        if (linkHostel)
        {
            var hostelId = await fixture.LinkBranchToHostelAsync(branch.TenantId, branch.BranchId);
            if (zone is not null)
            {
                await context.Hostels.IgnoreQueryFilters().Where(item => item.HostelId == hostelId)
                    .ExecuteUpdateAsync(set => set.SetProperty(item => item.TimeZone, zone));
            }
        }
        return branch.BranchId;
    }

    private async Task<Bed> AddTransferTargetAsync(Student student)
    {
        await using var context = fixture.CreateDbContext();
        context.BedAllocations.Add(new BedAllocation
        {
            TenantId = student.TenantId, StudentId = student.StudentId, BedId = fixture.Data.OccupiedBedA.BedId,
            AllocatedDate = DateTime.UtcNow.AddDays(-1), CreatedAt = DateTime.UtcNow.AddDays(-1), IsActive = true
        });
        var branch = new Branch
        {
            TenantId = student.TenantId, BranchCode = "ANTX", BranchName = "Analytics transfer branch",
            IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        var room = new Room
        {
            TenantId = student.TenantId, BranchId = branch.BranchId, RoomNumber = "ANTX-1",
            Capacity = 2, IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Rooms.Add(room);
        await context.SaveChangesAsync();
        var bed = new Bed
        {
            TenantId = student.TenantId, RoomId = room.RoomId, BedNumber = "ANTX-B1", IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Beds.Add(bed);
        await context.SaveChangesAsync();
        return bed;
    }
}
