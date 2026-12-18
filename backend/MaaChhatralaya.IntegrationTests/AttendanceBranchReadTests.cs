using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// The attendance reads accept an optional branchId that matches only the branch stored on each record,
/// never the student's current branch. Records without a stored branch (legacy) match no branch filter
/// and still appear when no filter is given. Access rules and tenant isolation are unchanged.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class AttendanceBranchReadTests(PostgresFixture fixture)
{
    private static readonly DateTime Day = new(2026, 6, 10, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task The_student_history_filters_by_the_stored_branch_and_never_by_the_current_one()
    {
        using var app = await StartAsync();
        var student = fixture.Data.StudentA;
        // The student's current branch is branchA. Their history was marked in branchA, then branchB, and a legacy row.
        var branchB = await AddBranchAsync();
        var inA = await InsertAsync(student, student.BranchId, Day);
        var inB = await InsertAsync(student, branchB, Day.AddDays(1));
        var legacy = await InsertAsync(student, null, Day.AddDays(2));

        Assert.Equal([inA], await StudentIdsAsync(app.Client, student.StudentId, student.BranchId));
        Assert.Equal([inB], await StudentIdsAsync(app.Client, student.StudentId, branchB));
        Assert.Equal([legacy, inB, inA], await StudentIdsAsync(app.Client, student.StudentId, null));
        Assert.DoesNotContain(legacy, await StudentIdsAsync(app.Client, student.StudentId, student.BranchId));
        Assert.DoesNotContain(legacy, await StudentIdsAsync(app.Client, student.StudentId, branchB));
    }

    [Fact]
    public async Task The_date_listing_filters_branch_a_and_branch_b_separately_and_keeps_legacy_rows_unfiltered()
    {
        using var app = await StartAsync();
        var first = fixture.Data.StudentA;
        var branchB = await AddBranchAsync();
        var second = await AddStudentAsync(branchB);
        var a = await InsertAsync(first, first.BranchId, Day);
        var b = await InsertAsync(second, branchB, Day);
        var legacy = await InsertAsync(first, null, Day.AddDays(-1));
        var legacyOnDay = await InsertAsync(second, null, Day.AddDays(-2));

        Assert.Equal([a], await DateIdsAsync(app.Client, Day, first.BranchId));
        Assert.Equal([b], await DateIdsAsync(app.Client, Day, branchB));
        Assert.Equal([a, b], await DateIdsAsync(app.Client, Day, null));
        Assert.Empty(await DateIdsAsync(app.Client, Day.AddDays(-1), first.BranchId));
        Assert.Equal([legacy], await DateIdsAsync(app.Client, Day.AddDays(-1), null));
        Assert.Equal([legacyOnDay], await DateIdsAsync(app.Client, Day.AddDays(-2), null));
    }

    [Fact]
    public async Task Records_marked_before_a_transfer_stay_under_the_original_branch()
    {
        using var app = await StartAsync();
        var student = fixture.Data.StudentA;
        await fixture.ClearAttendanceAsync(student.StudentId);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = student.StudentId, IsPresent = true, Remarks = "before" })).StatusCode);
        var destination = await AddTransferTargetAsync(student);

        var transfer = await app.Client.PostAsJsonAsync(
            $"/api/students/{student.StudentId}/transfer", new { destinationBedId = destination.BedId });

        Assert.Equal(HttpStatusCode.OK, transfer.StatusCode);
        Assert.Single(await StudentIdsAsync(app.Client, student.StudentId, student.BranchId));
        Assert.Empty(await StudentIdsAsync(app.Client, student.StudentId, await BranchOfAsync(student.StudentId)));
    }

    [Fact]
    public async Task A_foreign_or_missing_branch_is_not_found_and_other_tenants_records_never_appear()
    {
        using var app = await StartAsync();
        var own = fixture.Data.StudentA;
        var foreign = fixture.Data.StudentB;
        await InsertAsync(own, own.BranchId, Day);
        var foreignRecord = await InsertAsync(foreign, foreign.BranchId, Day);

        // Tenant A cannot filter by tenant B's branch, and a missing branch looks the same.
        foreach (var branchId in new[] { foreign.BranchId, 987_654L })
        {
            Assert.Equal(HttpStatusCode.NotFound,
                (await app.Client.GetAsync($"/api/Attendance/student/{own.StudentId}?branchId={branchId}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,
                (await app.Client.GetAsync($"/api/Attendance/date/{Day:yyyy-MM-dd}?branchId={branchId}")).StatusCode);
        }
        Assert.DoesNotContain(foreignRecord, await DateIdsAsync(app.Client, Day, null));
        Assert.Empty(await StudentIdsAsync(app.Client, foreign.StudentId, null));
        // Tenant B sees only its own record, and cannot use tenant A's branch either.
        using var clientB = await app.Factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-b"]);
        Assert.Equal([foreignRecord], await DateIdsAsync(clientB, Day, foreign.BranchId));
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientB.GetAsync($"/api/Attendance/date/{Day:yyyy-MM-dd}?branchId={own.BranchId}")).StatusCode);
    }

    [Fact]
    public async Task An_inactive_branch_can_still_be_read_for_history()
    {
        using var app = await StartAsync();
        var student = fixture.Data.StudentA;
        var record = await InsertAsync(student, student.BranchId, Day);
        await using (var context = fixture.CreateDbContext())
        {
            await context.Branches.IgnoreQueryFilters().Where(item => item.BranchId == student.BranchId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
        }

        Assert.Equal([record], await StudentIdsAsync(app.Client, student.StudentId, student.BranchId));
        Assert.Equal([record], await DateIdsAsync(app.Client, Day, student.BranchId));
    }

    [Theory]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.OK)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Existing_access_rules_apply_with_and_without_the_filter(string username, HttpStatusCode expected)
    {
        using var app = await StartAsync();
        var student = fixture.Data.StudentA;
        using var client = await app.Factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);

        foreach (var url in new[]
        {
            $"/api/Attendance/student/{student.StudentId}",
            $"/api/Attendance/student/{student.StudentId}?branchId={student.BranchId}",
            $"/api/Attendance/date/{Day:yyyy-MM-dd}",
            $"/api/Attendance/date/{Day:yyyy-MM-dd}?branchId={student.BranchId}"
        })
        {
            Assert.Equal(expected, (await client.GetAsync(url)).StatusCode);
        }
    }

    [Fact]
    public async Task Calls_without_the_filter_return_the_same_records_as_before()
    {
        using var app = await StartAsync();
        var student = fixture.Data.StudentA;
        var branchB = await AddBranchAsync();
        var records = new[]
        {
            await InsertAsync(student, student.BranchId, Day),
            await InsertAsync(student, branchB, Day.AddDays(1)),
            await InsertAsync(student, null, Day.AddDays(2))
        };

        var ids = await StudentIdsAsync(app.Client, student.StudentId, null);

        Assert.Equal(records.Reverse().ToList(), ids);
        using var body = JsonDocument.Parse(await app.Client.GetStringAsync($"/api/Attendance/student/{student.StudentId}"));
        var first = body.RootElement.GetProperty("data")[0];
        Assert.Equal(JsonValueKind.Null, first.GetProperty("branchId").ValueKind);
        Assert.True(first.TryGetProperty("attendanceDate", out _));
        Assert.True(first.TryGetProperty("isPresent", out _));
    }

    private sealed record App(ApiFactory Factory, HttpClient Client) : IDisposable
    {
        public void Dispose()
        {
            Client.Dispose();
            Factory.Dispose();
        }
    }

    private async Task<App> StartAsync()
    {
        await fixture.ResetAndSeedAsync();
        // The seed marks every student today; start from a clean slate.
        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentB.StudentId);
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
        var factory = new ApiFactory(fixture.ConnectionString);
        return new App(factory, await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]));
    }

    private static async Task<List<long>> StudentIdsAsync(HttpClient client, long studentId, long? branchId) =>
        await IdsAsync(client, $"/api/Attendance/student/{studentId}" + Filter(branchId));

    private static async Task<List<long>> DateIdsAsync(HttpClient client, DateTime date, long? branchId) =>
        (await IdsAsync(client, $"/api/Attendance/date/{date:yyyy-MM-dd}" + Filter(branchId))).Order().ToList();

    private static string Filter(long? branchId) => branchId is null ? string.Empty : $"?branchId={branchId}";

    private static async Task<List<long>> IdsAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("data").EnumerateArray().Select(item => item.GetProperty("attendanceId").GetInt64()).ToList();
    }

    private async Task<long> InsertAsync(Student student, long? branchId, DateTime date)
    {
        await using var context = fixture.CreateDbContext();
        var record = new Attendance
        {
            TenantId = student.TenantId, StudentId = student.StudentId, BranchId = branchId, IsPresent = true,
            AttendanceDate = date, CreatedAt = date
        };
        context.Attendances.Add(record);
        await context.SaveChangesAsync();
        return record.AttendanceId;
    }

    private async Task<long> BranchOfAsync(long studentId)
    {
        await using var context = fixture.CreateDbContext();
        return (await context.Students.IgnoreQueryFilters().SingleAsync(item => item.StudentId == studentId)).BranchId;
    }

    private async Task<long> AddBranchAsync()
    {
        await using var context = fixture.CreateDbContext();
        var branch = new Branch
        {
            TenantId = fixture.Data.TenantA.TenantId, BranchCode = $"RD{Guid.NewGuid():N}"[..10],
            BranchName = "Read branch", IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        return branch.BranchId;
    }

    private async Task<Student> AddStudentAsync(long branchId)
    {
        await using var context = fixture.CreateDbContext();
        var source = fixture.Data.StudentA;
        var student = new Student
        {
            TenantId = source.TenantId, StudentCode = "READ-STU-002", BranchId = branchId, RoomId = source.RoomId,
            BedId = source.BedId, FullName = "Second read student", MobileNumber = "9000000088",
            Email = "read2@integration.test", Address = "x", IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Students.Add(student);
        await context.SaveChangesAsync();
        return student;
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
            TenantId = student.TenantId, BranchCode = "RDTX", BranchName = "Read transfer branch",
            IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        var room = new Room
        {
            TenantId = student.TenantId, BranchId = branch.BranchId, RoomNumber = "RDTX-1",
            Capacity = 2, IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Rooms.Add(room);
        await context.SaveChangesAsync();
        var bed = new Bed
        {
            TenantId = student.TenantId, RoomId = room.RoomId, BedNumber = "RDTX-B1", IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Beds.Add(bed);
        await context.SaveChangesAsync();
        return bed;
    }
}
