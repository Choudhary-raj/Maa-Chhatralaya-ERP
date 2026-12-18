using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Bulk marking: explicitly selected, active students of one active branch (linked to an active hostel) get
/// a Present/Absent record for the hostel-local date, with the branch stored. All or nothing, with audit.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class BulkAttendanceTests(PostgresFixture fixture)
{
    private static readonly DateTime Day = new(2026, 6, 10, 0, 0, 0, DateTimeKind.Utc);
    private const string Instant = "2026-06-10T04:00:00Z";
    private int _seq;

    [Fact]
    public async Task A_mixed_batch_marks_only_the_selected_students_with_branch_date_and_audit()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        var present = await AddStudentAsync(branch);
        var absent = await AddStudentAsync(branch);
        var other = await AddStudentAsync(branch);
        var unselected = await AddStudentAsync(branch);
        var auditBefore = await AuditCountAsync();

        using var response = await app.Client.PostAsJsonAsync("/api/Attendance/mark/bulk", new
        {
            BranchId = branch,
            Entries = new object[]
            {
                new { StudentId = present, IsPresent = true, Remarks = "on time" },
                new { StudentId = absent, IsPresent = false, Remarks = "sick" },
                new { StudentId = other, IsPresent = true }
            }
        });

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
        var data = JsonDocument.Parse(body).RootElement.GetProperty("data");
        Assert.Equal(3, data.GetProperty("markedCount").GetInt32());
        Assert.Equal(2, data.GetProperty("presentCount").GetInt32());
        Assert.Equal(1, data.GetProperty("absentCount").GetInt32());
        Assert.Equal(Day, data.GetProperty("date").GetDateTime().ToUniversalTime());
        await using var context = fixture.CreateDbContext();
        var rows = await context.Attendances.Where(item => new[] { present, absent, other, unselected }.Contains(item.StudentId)).ToListAsync();
        Assert.Equal(3, rows.Count);
        Assert.All(rows, row =>
        {
            Assert.Equal(branch, row.BranchId);
            Assert.Equal(Day, row.AttendanceDate);
            Assert.Equal(fixture.Data.TenantA.TenantId, row.TenantId);
        });
        Assert.True(rows.Single(row => row.StudentId == present).IsPresent);
        Assert.False(rows.Single(row => row.StudentId == absent).IsPresent);
        Assert.Equal("sick", rows.Single(row => row.StudentId == absent).Remarks);
        Assert.DoesNotContain(rows, row => row.StudentId == unselected); // never auto-marked
        Assert.Equal(auditBefore + 3, await AuditCountAsync());
        Assert.Equal(rows.Select(row => row.AttendanceId).Order(), data.GetProperty("attendanceIds").EnumerateArray().Select(item => item.GetInt64()).Order());
    }

    [Fact]
    public async Task A_duplicate_student_in_the_batch_is_refused_and_nothing_is_written()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        var one = await AddStudentAsync(branch);
        var two = await AddStudentAsync(branch);

        await AssertRefusedAsync(app, HttpStatusCode.Conflict, branch, [one, two, one], "more than once");
    }

    [Fact]
    public async Task An_already_marked_student_refuses_the_whole_batch_and_keeps_the_existing_record()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        var marked = await AddStudentAsync(branch);
        var fresh = await AddStudentAsync(branch);
        await SeedRecordAsync(marked, branch, Day, present: false, remarks: "original");

        await AssertRefusedAsync(app, HttpStatusCode.Conflict, branch, [fresh, marked], "already been marked");

        await using var context = fixture.CreateDbContext();
        var kept = await context.Attendances.SingleAsync(item => item.StudentId == marked);
        Assert.False(kept.IsPresent);
        Assert.Equal("original", kept.Remarks);
    }

    [Fact]
    public async Task An_inactive_student_refuses_the_whole_batch()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        var active = await AddStudentAsync(branch);
        var inactive = await AddStudentAsync(branch, active: false);

        await AssertRefusedAsync(app, HttpStatusCode.Conflict, branch, [active, inactive], "inactive student");
    }

    [Fact]
    public async Task Students_of_another_branch_or_tenant_and_foreign_branches_are_refused()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        var secondBranch = await AddBranchAsync(app.HostelId);
        var mine = await AddStudentAsync(branch);
        var inOtherBranch = await AddStudentAsync(secondBranch);
        var foreignStudent = fixture.Data.StudentB.StudentId;

        await AssertRefusedAsync(app, HttpStatusCode.Conflict, branch, [mine, inOtherBranch], "does not belong to branch");
        await AssertRefusedAsync(app, HttpStatusCode.NotFound, branch, [mine, foreignStudent], "not found");
        await AssertRefusedAsync(app, HttpStatusCode.NotFound, branch, [mine, 987_654], "not found");
        await AssertRefusedAsync(app, HttpStatusCode.NotFound, fixture.Data.StudentB.BranchId, [foreignStudent], "Branch not found");
        await AssertRefusedAsync(app, HttpStatusCode.NotFound, 987_654, [mine], "Branch not found");
        // Tenant B cannot touch tenant A's branch or students either.
        using var clientB = await ClientAsync(app, "superadmin-b");
        using var crossTenant = await clientB.PostAsJsonAsync("/api/Attendance/mark/bulk", BatchOf(branch, [mine]));
        Assert.Equal(HttpStatusCode.NotFound, crossTenant.StatusCode);
        Assert.Equal(0, await RecordCountAsync(mine));
    }

    [Fact]
    public async Task An_inactive_unlinked_or_inactive_hostel_branch_cannot_be_marked()
    {
        await using var app = await StartAsync(Instant);
        var inactiveBranch = await AddBranchAsync(app.HostelId, active: false);
        var unlinked = await AddBranchAsync(null);
        var inactiveHostelBranch = await AddBranchAsync(await AddHostelAsync("Asia/Kolkata", active: false));
        foreach (var branch in new[] { inactiveBranch, unlinked, inactiveHostelBranch })
        {
            var student = await AddStudentAsync(branch);
            await AssertRefusedAsync(app, HttpStatusCode.Conflict, branch, [student], "active hostel");
        }
    }

    [Fact]
    public async Task The_date_is_the_hostel_local_date_of_the_branch()
    {
        // 12:00 UTC on 10 June is already 11 June in Auckland.
        await using var app = await StartAsync("2026-06-10T12:00:00Z");
        var auckland = await AddBranchAsync(await AddHostelAsync("Pacific/Auckland"));
        var student = await AddStudentAsync(auckland);

        using var response = await app.Client.PostAsJsonAsync("/api/Attendance/mark/bulk", BatchOf(auckland, [student]));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = fixture.CreateDbContext();
        Assert.Equal(Day.AddDays(1), (await context.Attendances.SingleAsync(item => item.StudentId == student)).AttendanceDate);
    }

    [Fact]
    public async Task A_failure_part_way_rolls_back_every_record_and_audit_entry()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        var students = new[] { await AddStudentAsync(branch), await AddStudentAsync(branch), await AddStudentAsync(branch) };
        var failing = students.Order().ElementAt(1);
        var auditBefore = await AuditCountAsync();
        // The audit entry of the second student (in id order) fails after its attendance row was written.
        await ExecuteAsync($$"""
            CREATE FUNCTION public.fail_bulk_attendance_audit() RETURNS trigger LANGUAGE plpgsql AS $t$
            BEGIN
                IF NEW."Description" LIKE 'Attendance marked for student {{failing}} %' THEN
                    RAISE EXCEPTION 'Injected audit failure';
                END IF;
                RETURN NEW;
            END; $t$;
            CREATE TRIGGER tr_fail_bulk_attendance_audit BEFORE INSERT ON public."AuditLogs"
                FOR EACH ROW EXECUTE FUNCTION public.fail_bulk_attendance_audit();
            """);
        try
        {
            using var response = await app.Client.PostAsJsonAsync("/api/Attendance/mark/bulk", BatchOf(branch, students));
            Assert.False(response.IsSuccessStatusCode);
        }
        finally
        {
            await ExecuteAsync("""
                DROP TRIGGER IF EXISTS tr_fail_bulk_attendance_audit ON public."AuditLogs";
                DROP FUNCTION IF EXISTS public.fail_bulk_attendance_audit();
                """);
        }

        foreach (var student in students)
        {
            Assert.Equal(0, await RecordCountAsync(student));
        }
        Assert.Equal(auditBefore, await AuditCountAsync());
        // The same batch works once the failure is gone: nothing was left half done.
        using var retry = await app.Client.PostAsJsonAsync("/api/Attendance/mark/bulk", BatchOf(branch, students));
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
    }

    [Fact]
    public async Task Overlapping_concurrent_batches_let_exactly_one_win_and_never_leave_a_partial_batch()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        var shared = await AddStudentAsync(branch);
        var onlyFirst = await AddStudentAsync(branch);
        var onlySecond = await AddStudentAsync(branch);
        using var first = await ClientAsync(app, "admin-a");
        using var second = await ClientAsync(app, "warden-a");

        var results = await Task.WhenAll(
            first.PostAsJsonAsync("/api/Attendance/mark/bulk", BatchOf(branch, [onlyFirst, shared])),
            second.PostAsJsonAsync("/api/Attendance/mark/bulk", BatchOf(branch, [shared, onlySecond])));

        Assert.Single(results, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, response => response.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(1, await RecordCountAsync(shared));
        var winnerFirst = results[0].StatusCode == HttpStatusCode.OK;
        Assert.Equal(winnerFirst ? 1 : 0, await RecordCountAsync(onlyFirst));
        Assert.Equal(winnerFirst ? 0 : 1, await RecordCountAsync(onlySecond));
    }

    [Fact]
    public async Task Invalid_batches_are_rejected()
    {
        await using var app = await StartAsync(Instant);
        var branch = fixture.Data.StudentA.BranchId;
        var student = await AddStudentAsync(branch);

        var empty = await app.Client.PostAsJsonAsync("/api/Attendance/mark/bulk", new { BranchId = branch, Entries = Array.Empty<object>() });
        var noStatus = await app.Client.PostAsJsonAsync("/api/Attendance/mark/bulk",
            new { BranchId = branch, Entries = new[] { new { StudentId = student } } });
        var tooMany = await app.Client.PostAsJsonAsync("/api/Attendance/mark/bulk",
            new { BranchId = branch, Entries = Enumerable.Range(1, 501).Select(index => new { StudentId = (long)index, IsPresent = true }).ToArray() });
        var noBranch = await app.Client.PostAsJsonAsync("/api/Attendance/mark/bulk", BatchOf(0, [student]));

        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noStatus.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noBranch.StatusCode);
        Assert.Equal(0, await RecordCountAsync(student));
    }

    [Fact]
    public async Task Single_marking_is_unchanged_and_sees_bulk_records_as_already_marked()
    {
        await using var app = await StartAsync(Instant, keepSeededStudents: true);
        var seeded = fixture.Data.StudentA;
        var bulk = await AddStudentAsync(seeded.BranchId);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PostAsJsonAsync("/api/Attendance/mark/bulk", BatchOf(seeded.BranchId, [bulk]))).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = seeded.StudentId, IsPresent = true, Remarks = "single" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = seeded.StudentId, IsPresent = true, Remarks = "again" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = bulk, IsPresent = false, Remarks = "after bulk" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await app.Client.GetAsync($"/api/Attendance/date/2026-06-10?branchId={seeded.BranchId}")).StatusCode);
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
        var branch = fixture.Data.StudentA.BranchId;
        var student = await AddStudentAsync(branch);
        using var client = await ClientAsync(app, username);

        using var response = await client.PostAsJsonAsync("/api/Attendance/mark/bulk", BatchOf(branch, [student]));

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(expected == HttpStatusCode.OK ? 1 : 0, await RecordCountAsync(student));
    }

    private static object BatchOf(long branchId, long[] studentIds) => new
    {
        BranchId = branchId,
        Entries = studentIds.Select(id => new { StudentId = id, IsPresent = true, Remarks = "bulk" }).ToArray()
    };

    /// <summary>The batch is refused with the status, mentions the text, and no record or audit entry is left.</summary>
    private async Task AssertRefusedAsync(App app, HttpStatusCode status, long branchId, long[] studentIds, string message)
    {
        var auditBefore = await AuditCountAsync();
        var recordsBefore = await TotalRecordsAsync();
        using var response = await app.Client.PostAsJsonAsync("/api/Attendance/mark/bulk", BatchOf(branchId, studentIds));
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == status, $"{(int)response.StatusCode} {body}");
        Assert.Contains(message, body, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(recordsBefore, await TotalRecordsAsync());
        Assert.Equal(auditBefore, await AuditCountAsync());
    }

    private async Task<int> RecordCountAsync(long studentId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Attendances.IgnoreQueryFilters().CountAsync(item => item.StudentId == studentId);
    }

    private async Task<int> TotalRecordsAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.Attendances.IgnoreQueryFilters().CountAsync();
    }

    private async Task<int> AuditCountAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.AuditLogs.IgnoreQueryFilters().CountAsync(item => item.ModuleName == "Attendance");
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task SeedRecordAsync(long studentId, long? branchId, DateTime date, bool present, string remarks)
    {
        await using var context = fixture.CreateDbContext();
        context.Attendances.Add(new Attendance
        {
            TenantId = fixture.Data.TenantA.TenantId, StudentId = studentId, BranchId = branchId,
            IsPresent = present, Remarks = remarks, AttendanceDate = date, CreatedAt = date
        });
        await context.SaveChangesAsync();
    }

    private async Task<long> AddStudentAsync(long branchId, bool active = true)
    {
        var template = fixture.Data.StudentA;
        await using var context = fixture.CreateDbContext();
        var n = Interlocked.Increment(ref _seq);
        var student = new Student
        {
            TenantId = template.TenantId, StudentCode = $"BLK-{Guid.NewGuid():N}"[..14], BranchId = branchId,
            RoomId = template.RoomId, BedId = template.BedId, FullName = $"Bulk Student {n}",
            MobileNumber = $"97{Random.Shared.NextInt64(10_000_000, 99_999_999)}",
            Email = $"b{n}-{Guid.NewGuid():N}@integration.test", Address = "x", IsActive = active,
            CreatedAt = DateTime.UtcNow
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
            TenantId = fixture.Data.TenantA.TenantId, HostelName = "Bulk hostel", HostelCode = $"BH{Guid.NewGuid():N}"[..10],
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
            TenantId = fixture.Data.TenantA.TenantId, HostelId = hostelId, BranchCode = $"BB{Guid.NewGuid():N}"[..10],
            BranchName = "Bulk branch", IsActive = true, CreatedAt = DateTime.UtcNow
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
