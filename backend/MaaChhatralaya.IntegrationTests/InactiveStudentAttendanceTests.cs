using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// An inactive student gets no new attendance record (409, nothing written, no audit entry). Existing records
/// stay readable and correctable, and the pending list is unchanged.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class InactiveStudentAttendanceTests(PostgresFixture fixture)
{
    [Fact]
    public async Task An_active_student_can_be_marked()
    {
        await using var app = await StartAsync();
        var student = fixture.Data.StudentA.StudentId;

        using var response = await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = student, IsPresent = true, Remarks = "ok" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, await AttendanceCountAsync(student));
    }

    [Fact]
    public async Task An_inactive_student_is_refused_with_409_and_nothing_is_written()
    {
        await using var app = await StartAsync();
        var student = fixture.Data.StudentA.StudentId;
        await SetActiveAsync(student, false);
        var auditBefore = await AuditCountAsync();

        using var response = await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = student, IsPresent = true, Remarks = "no" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("BUSINESS_RULE", error.GetProperty("ErrorCode").GetString());
        Assert.Contains("inactive student", error.GetProperty("Message").GetString());
        Assert.Equal(0, await AttendanceCountAsync(student));
        Assert.Equal(auditBefore, await AuditCountAsync());
    }

    [Fact]
    public async Task Reactivating_the_student_allows_marking_again()
    {
        await using var app = await StartAsync();
        var student = fixture.Data.StudentA.StudentId;
        await SetActiveAsync(student, false);
        Assert.Equal(HttpStatusCode.Conflict, (await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = student, IsPresent = true, Remarks = "no" })).StatusCode);

        await SetActiveAsync(student, true);

        Assert.Equal(HttpStatusCode.OK, (await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = student, IsPresent = true, Remarks = "yes" })).StatusCode);
    }

    [Fact]
    public async Task Existing_records_of_a_student_who_later_became_inactive_stay_readable_and_correctable()
    {
        await using var app = await StartAsync();
        var student = fixture.Data.StudentA.StudentId;
        Assert.Equal(HttpStatusCode.OK, (await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = student, IsPresent = true, Remarks = "before" })).StatusCode);
        await SetActiveAsync(student, false);
        long attendanceId;
        await using (var context = fixture.CreateDbContext())
        {
            attendanceId = (await context.Attendances.SingleAsync(item => item.StudentId == student)).AttendanceId;
        }

        using var history = await app.Client.GetAsync($"/api/Attendance/student/{student}");
        using var corrected = await app.Client.PostAsJsonAsync($"/api/Attendance/{attendanceId}/corrections",
            new { IsPresent = false, Remarks = "fixed", Reason = "Wrong status", ExpectedVersion = 0 });

        Assert.Equal(HttpStatusCode.OK, history.StatusCode);
        Assert.Contains("\"isPresent\":true", await history.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, corrected.StatusCode);
        await using var verify = fixture.CreateDbContext();
        Assert.False((await verify.Attendances.SingleAsync(item => item.AttendanceId == attendanceId)).IsPresent);
        // Still no new record for the same student.
        Assert.Equal(1, await AttendanceCountAsync(student));
    }

    [Fact]
    public async Task Tenant_isolation_is_unchanged_and_an_inactive_foreign_student_is_still_not_found()
    {
        await using var app = await StartAsync();
        var foreign = fixture.Data.StudentB.StudentId;
        await SetActiveAsync(foreign, false);

        using var response = await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = foreign, IsPresent = true, Remarks = "x" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        // Tenant B can still mark its own active students only.
        using var clientB = await ClientAsync(app, "superadmin-b");
        Assert.Equal(HttpStatusCode.Conflict, (await clientB.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = foreign, IsPresent = true, Remarks = "x" })).StatusCode);
    }

    [Fact]
    public async Task The_pending_list_still_leaves_out_inactive_students_and_lists_active_ones()
    {
        await using var app = await StartAsync();
        var active = fixture.Data.StudentA;
        await using (var context = fixture.CreateDbContext())
        {
            var clone = await context.Students.SingleAsync(item => item.StudentId == active.StudentId);
            context.Students.Add(new MaaChhatralaya.Domain.Entities.Student
            {
                TenantId = clone.TenantId, StudentCode = "INACT-1", BranchId = clone.BranchId, RoomId = clone.RoomId,
                BedId = clone.BedId, FullName = "Inactive", MobileNumber = "9811111111",
                Email = "inactive@integration.test", Address = "x", IsActive = false, CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        using var response = await app.Client.GetAsync($"/api/Attendance/pending/branch/{active.BranchId}");
        var data = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("data");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([active.StudentId],
            data.GetProperty("students").EnumerateArray().Select(item => item.GetProperty("studentId").GetInt64()).ToList());
    }

    private async Task SetActiveAsync(long studentId, bool active)
    {
        await using var context = fixture.CreateDbContext();
        await context.Students.IgnoreQueryFilters().Where(item => item.StudentId == studentId)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, active));
    }

    private async Task<int> AttendanceCountAsync(long studentId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Attendances.IgnoreQueryFilters().CountAsync(item => item.StudentId == studentId);
    }

    private async Task<int> AuditCountAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.AuditLogs.IgnoreQueryFilters().CountAsync(item => item.ModuleName == "Attendance");
    }

    private sealed record App(ApiFactory Factory, HttpClient Client) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            Client.Dispose();
            Factory.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    private async Task<App> StartAsync()
    {
        await fixture.ResetAndSeedAsync();
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantB.TenantId, fixture.Data.StudentB.BranchId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentB.StudentId);
        var factory = new ApiFactory(fixture.ConnectionString);
        var app = new App(factory, null!);
        return app with { Client = await ClientAsync(app, "admin-a") };
    }

    private async Task<HttpClient> ClientAsync(App app, string username)
        => await app.Factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);
}
