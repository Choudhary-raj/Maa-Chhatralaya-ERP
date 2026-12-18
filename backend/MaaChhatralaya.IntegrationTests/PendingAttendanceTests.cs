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
/// Pending = active students whose current branch is the requested one and who have no attendance record
/// (present or absent) for the branch's hostel-local date. Pending is never absent, and nothing is written.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class PendingAttendanceTests(PostgresFixture fixture)
{
    private static readonly DateTime Day = new(2026, 6, 10, 0, 0, 0, DateTimeKind.Utc);
    private const string Instant = "2026-06-10T04:00:00Z";
    private int _seq;

    [Fact]
    public async Task Present_absent_and_pending_students_are_kept_apart()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        var present = await AddStudentAsync(branch);
        var absent = await AddStudentAsync(branch);
        var pendingOne = await AddStudentAsync(branch);
        var pendingTwo = await AddStudentAsync(branch);
        await MarkAsync(present, branch, Day, true);
        await MarkAsync(absent, branch, Day, false);
        await MarkAsync(pendingOne, branch, Day.AddDays(-1), true); // yesterday does not count
        var attendancesBefore = await CountAttendancesAsync();

        var data = await DataAsync(app.Client, $"/api/Attendance/pending/branch/{branch}");

        Assert.Equal(branch, data.GetProperty("branchId").GetInt64());
        Assert.Equal(Day, data.GetProperty("date").GetDateTime().ToUniversalTime());
        Assert.Equal(4, data.GetProperty("eligibleStudents").GetInt32());
        Assert.Equal(2, data.GetProperty("markedCount").GetInt32());
        Assert.Equal(2, data.GetProperty("pendingCount").GetInt32());
        var students = data.GetProperty("students").EnumerateArray().ToList();
        Assert.Equal(new[] { pendingOne, pendingTwo }.Order(),
            students.Select(item => item.GetProperty("studentId").GetInt64()).Order());
        var first = students[0];
        Assert.False(string.IsNullOrEmpty(first.GetProperty("studentCode").GetString()));
        Assert.False(string.IsNullOrEmpty(first.GetProperty("fullName").GetString()));
        Assert.True(first.GetProperty("roomId").GetInt64() > 0);
        Assert.True(first.GetProperty("bedId").GetInt64() > 0);
        Assert.Equal(attendancesBefore, await CountAttendancesAsync()); // read-only, no automatic absent
    }

    [Fact]
    public async Task Only_the_requested_branchs_current_students_are_listed()
    {
        await using var app = await StartAsync(Instant);
        var one = fixture.Data.StudentA.BranchId;
        var two = await AddBranchAsync(app.HostelId);
        var inOne = await AddStudentAsync(one);
        var inTwo = await AddStudentAsync(two);

        Assert.Equal([inOne], await PendingIdsAsync(app.Client, one));
        Assert.Equal([inTwo], await PendingIdsAsync(app.Client, two));
    }

    [Fact]
    public async Task A_transferred_student_is_pending_in_the_new_branch_and_gone_from_the_old()
    {
        await using var app = await StartAsync(Instant);
        var oldBranch = fixture.Data.StudentA.BranchId;
        var newBranch = await AddBranchAsync(app.HostelId);
        var moved = await AddStudentAsync(oldBranch);
        var markedThenMoved = await AddStudentAsync(oldBranch);
        await MarkAsync(markedThenMoved, oldBranch, Day, true);
        await using (var context = fixture.CreateDbContext())
        {
            await context.Students.IgnoreQueryFilters().Where(item => item.StudentId == moved || item.StudentId == markedThenMoved)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.BranchId, newBranch));
        }

        Assert.Empty(await PendingIdsAsync(app.Client, oldBranch));
        // Already marked today (in the old branch): one record per day, so not pending in the new branch.
        Assert.Equal([moved], await PendingIdsAsync(app.Client, newBranch));
    }

    [Fact]
    public async Task Inactive_students_and_a_student_without_records_in_legacy_rows_are_handled()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        var active = await AddStudentAsync(branch);
        await AddStudentAsync(branch, active: false);
        var legacyMarked = await AddStudentAsync(branch);
        await MarkAsync(legacyMarked, null, Day, true); // a record without a branch still means "marked"

        var data = await DataAsync(app.Client, $"/api/Attendance/pending/branch/{branch}");

        Assert.Equal([active], data.GetProperty("students").EnumerateArray().Select(item => item.GetProperty("studentId").GetInt64()).ToList());
        Assert.Equal(2, data.GetProperty("eligibleStudents").GetInt32());
    }

    [Fact]
    public async Task Every_student_marked_gives_an_empty_list()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        await MarkAsync(await AddStudentAsync(branch), branch, Day, false);

        var data = await DataAsync(app.Client, $"/api/Attendance/pending/branch/{branch}");

        Assert.Empty(data.GetProperty("students").EnumerateArray());
        Assert.Equal(0, data.GetProperty("pendingCount").GetInt32());
        Assert.Equal(1, data.GetProperty("markedCount").GetInt32());

        var emptyBranch = await AddBranchAsync(app.HostelId);
        Assert.Empty(await PendingIdsAsync(app.Client, emptyBranch));
    }

    [Fact]
    public async Task The_date_is_the_branchs_hostel_local_date()
    {
        // 12:00 UTC on 10 June: still 10 June in Kolkata, already 11 June in Auckland.
        await using var app = await StartAsync("2026-06-10T12:00:00Z");
        var kolkata = fixture.Data.StudentA.BranchId;
        var auckland = await AddBranchAsync(await AddHostelAsync("Pacific/Auckland"));
        var inKolkata = await AddStudentAsync(kolkata);
        var inAuckland = await AddStudentAsync(auckland);
        await MarkAsync(inKolkata, kolkata, Day, true);
        await MarkAsync(inAuckland, auckland, Day, true); // 10 June is yesterday in Auckland

        var kolkataData = await DataAsync(app.Client, $"/api/Attendance/pending/branch/{kolkata}");
        var aucklandData = await DataAsync(app.Client, $"/api/Attendance/pending/branch/{auckland}");

        Assert.Equal(Day, kolkataData.GetProperty("date").GetDateTime().ToUniversalTime());
        Assert.Equal(0, kolkataData.GetProperty("pendingCount").GetInt32());
        Assert.Equal(Day.AddDays(1), aucklandData.GetProperty("date").GetDateTime().ToUniversalTime());
        Assert.Equal("Pacific/Auckland", aucklandData.GetProperty("timeZone").GetString());
        Assert.Equal([inAuckland], await PendingIdsAsync(app.Client, auckland));
    }

    [Fact]
    public async Task An_inactive_branch_or_hostel_or_a_branch_without_a_hostel_cannot_be_listed()
    {
        await using var app = await StartAsync(Instant);
        var inactiveBranch = await AddBranchAsync(app.HostelId, active: false);
        var unlinked = await AddBranchAsync(null);
        var inactiveHostelBranch = await AddBranchAsync(await AddHostelAsync("Asia/Kolkata", active: false));
        await AddStudentAsync(inactiveBranch);

        foreach (var branch in new[] { inactiveBranch, unlinked, inactiveHostelBranch })
        {
            Assert.Equal(HttpStatusCode.Conflict,
                (await app.Client.GetAsync($"/api/Attendance/pending/branch/{branch}")).StatusCode);
        }
    }

    [Fact]
    public async Task A_foreign_or_missing_branch_is_not_found_and_tenants_stay_apart()
    {
        await using var app = await StartAsync(Instant);
        var own = fixture.Data.StudentA.BranchId;
        var foreign = fixture.Data.StudentB.BranchId;
        var ownStudent = await AddStudentAsync(own);
        var foreignStudent = await AddStudentAsync(foreign, tenantId: fixture.Data.TenantB.TenantId);

        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync($"/api/Attendance/pending/branch/{foreign}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Client.GetAsync("/api/Attendance/pending/branch/987654")).StatusCode);
        Assert.Equal([ownStudent], await PendingIdsAsync(app.Client, own));
        using var clientB = await ClientAsync(app, "superadmin-b");
        Assert.Equal([foreignStudent], await PendingIdsAsync(clientB, foreign));
        Assert.Equal(HttpStatusCode.NotFound, (await clientB.GetAsync($"/api/Attendance/pending/branch/{own}")).StatusCode);
    }

    [Theory]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Existing_access_rules_apply(string username, HttpStatusCode expected)
    {
        await using var app = await StartAsync(Instant);
        using var client = await ClientAsync(app, username);

        Assert.Equal(expected,
            (await client.GetAsync($"/api/Attendance/pending/branch/{fixture.Data.StudentA.BranchId}")).StatusCode);
    }

    [Fact]
    public async Task Existing_marking_and_listing_still_work_and_marking_removes_a_student_from_pending()
    {
        await using var app = await StartAsync(Instant, keepSeededStudents: true);
        var branch = fixture.Data.StudentA.BranchId;
        var student = fixture.Data.StudentA.StudentId;
        Assert.Equal([student], await PendingIdsAsync(app.Client, branch));

        Assert.Equal(HttpStatusCode.OK, (await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = student, IsPresent = false, Remarks = "x" })).StatusCode);

        Assert.Empty(await PendingIdsAsync(app.Client, branch));
        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync("/api/Attendance/date/2026-06-10")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync("/api/Attendance/analytics/summary")).StatusCode);
    }

    private static async Task<List<long>> PendingIdsAsync(HttpClient client, long branchId)
    {
        var data = await DataAsync(client, $"/api/Attendance/pending/branch/{branchId}");
        return data.GetProperty("students").EnumerateArray().Select(item => item.GetProperty("studentId").GetInt64()).ToList();
    }

    private static async Task<JsonElement> DataAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{(int)response.StatusCode} {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("data").Clone();
    }

    private async Task<int> CountAttendancesAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.Attendances.IgnoreQueryFilters().CountAsync();
    }

    private async Task MarkAsync(long studentId, long? branchId, DateTime date, bool present)
    {
        await using var context = fixture.CreateDbContext();
        context.Attendances.Add(new Attendance
        {
            TenantId = fixture.Data.TenantA.TenantId, StudentId = studentId, BranchId = branchId,
            IsPresent = present, AttendanceDate = date, CreatedAt = date
        });
        await context.SaveChangesAsync();
    }

    private async Task<long> AddStudentAsync(long branchId, bool active = true, long? tenantId = null)
    {
        var tenant = tenantId ?? fixture.Data.TenantA.TenantId;
        var template = tenant == fixture.Data.TenantA.TenantId ? fixture.Data.StudentA : fixture.Data.StudentB;
        await using var context = fixture.CreateDbContextForTenant(tenant);
        var n = Interlocked.Increment(ref _seq);
        var student = new Student
        {
            TenantId = tenant, StudentCode = $"PND-{Guid.NewGuid():N}"[..14], BranchId = branchId,
            RoomId = template.RoomId, BedId = template.BedId, FullName = $"Pending Student {n}",
            MobileNumber = $"98{Random.Shared.NextInt64(10_000_000, 99_999_999)}", Email = $"p{n}-{Guid.NewGuid():N}@integration.test",
            Address = "x", IsActive = active, CreatedAt = DateTime.UtcNow
        };
        context.Students.Add(student);
        await context.SaveChangesAsync();
        return student.StudentId;
    }

    private async Task<long> AddHostelAsync(string zone, bool active = true)
    {
        await using var context = fixture.CreateDbContext();
        var hostel = new Hostel
        {
            TenantId = fixture.Data.TenantA.TenantId, HostelName = "Pending hostel", HostelCode = $"PH{Guid.NewGuid():N}"[..10],
            Address = "x", TimeZone = zone, IsActive = active, CreatedAt = DateTime.UtcNow
        };
        context.Hostels.Add(hostel);
        await context.SaveChangesAsync();
        return hostel.HostelId;
    }

    private async Task<long> AddBranchAsync(long? hostelId, bool active = true)
    {
        await using var context = fixture.CreateDbContext();
        var branch = new Branch
        {
            TenantId = fixture.Data.TenantA.TenantId, HostelId = hostelId, BranchCode = $"PB{Guid.NewGuid():N}"[..10],
            BranchName = "Pending branch", IsActive = true, CreatedAt = DateTime.UtcNow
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

    private async Task<App> StartAsync(string instant, bool keepSeededStudents = false)
    {
        await fixture.ResetAndSeedAsync();
        var hostelId = await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantB.TenantId, fixture.Data.StudentB.BranchId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentB.StudentId);
        if (!keepSeededStudents)
        {
            // The seeded students would otherwise be pending in the seeded branches; tests add their own.
            await using var context = fixture.CreateDbContext();
            await context.Students.IgnoreQueryFilters()
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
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
}
