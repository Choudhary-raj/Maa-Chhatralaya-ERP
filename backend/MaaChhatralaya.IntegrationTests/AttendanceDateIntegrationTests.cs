using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.Attendance;
using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// The date parameters of the attendance read APIs are calendar dates. The date is used exactly
/// as written; a time or offset in the input never moves it to another day.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class AttendanceDateIntegrationTests(PostgresFixture fixture)
{
    private const string Day = "2026-01-01";

    [Theory]
    [InlineData("2026-01-01")]
    [InlineData("2026-01-01T00:00:00")]
    [InlineData("2026-01-01T23:59:59")]
    [InlineData("2026-01-01T00:00:00Z")]
    [InlineData("2026-01-01T23:59:59Z")]
    [InlineData("2026-01-01T00:00:00%2B05:30")] // local midnight in India is still 31 December in UTC
    [InlineData("2026-01-01T23:00:00-08:00")]   // and this instant is already 2 January in UTC
    public async Task Date_lookup_uses_the_calendar_date_as_written(string input)
    {
        using var context = await StartAsync();

        var records = await ReadAsync(context.Client, $"/api/Attendance/date/{input}");

        Assert.Equal(new[] { "first", "last" }, Remarks(records));
    }

    [Theory]
    [InlineData("2025-12-31", "before")]
    [InlineData("2026-01-02", "after")]
    public async Task Date_lookup_does_not_include_neighbouring_days(string input, string expected)
    {
        using var context = await StartAsync();

        var records = await ReadAsync(context.Client, $"/api/Attendance/date/{input}");

        Assert.Equal(new[] { expected }, Remarks(records));
    }

    [Theory]
    [InlineData("UTC")]
    [InlineData("Asia/Kolkata")]
    [InlineData("America/Los_Angeles")]
    public async Task Date_and_range_results_do_not_depend_on_the_database_session_time_zone(string zone)
    {
        using var context = await StartAsync($";Timezone={zone}");

        var records = await ReadAsync(context.Client, $"/api/Attendance/date/{Day}");
        var range = await RangeAsync(context.Client, Day, Day);

        Assert.Equal(new[] { "first", "last" }, Remarks(records));
        Assert.Equal(100m, range.AverageAttendancePercentage);
    }

    [Theory]
    [InlineData("2026-01-01", "2026-01-01")]
    [InlineData("2026-01-01T23:59:59", "2026-01-01T00:00:00")]
    [InlineData("2026-01-01T00:00:00Z", "2026-01-01T00:00:00Z")]
    [InlineData("2026-01-01T00:00:00%2B05:30", "2026-01-01T23:00:00-08:00")]
    public async Task Range_analytics_includes_both_boundary_days_in_full(string from, string to)
    {
        using var context = await StartAsync();

        var oneDay = await RangeAsync(context.Client, from, to);
        var threeDays = await RangeAsync(context.Client, "2025-12-31", "2026-01-02");

        // Two students in the tenant, both present on 1 January.
        Assert.Equal(100m, oneDay.LowestAttendancePercentage);
        // 31 December absent (0), 1 January both (100), 2 January one of two (50).
        Assert.Equal(0m, threeDays.LowestAttendancePercentage);
        Assert.Equal(100m, threeDays.HighestAttendancePercentage);
        Assert.Equal(50m, threeDays.AverageAttendancePercentage);
    }

    [Theory]
    [InlineData("/api/Attendance/date/not-a-date")]
    [InlineData("/api/Attendance/date/2026-02-30")]
    [InlineData("/api/Attendance/date/2026-13-01")]
    [InlineData("/api/Attendance/analytics/range?fromDate=nonsense&toDate=2026-01-01")]
    [InlineData("/api/Attendance/analytics/range?fromDate=2026-01-01&toDate=2026-02-30")]
    [InlineData("/api/Attendance/analytics/range")]
    [InlineData("/api/Attendance/analytics/range?fromDate=2026-01-01")]
    [InlineData("/api/Attendance/analytics/range?toDate=2026-01-01")]
    [InlineData("/api/Attendance/analytics/range?fromDate=2026-01-02&toDate=2026-01-01")]
    public async Task Invalid_dates_and_ranges_are_rejected(string url)
    {
        using var context = await StartAsync();

        using var response = await context.Client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Date_reads_stay_within_the_callers_tenant()
    {
        using var context = await StartAsync();
        using var other = await context.Factory.CreateAuthenticatedClientAsync(
            fixture.Data.Users["superadmin-b"]);

        var records = await ReadAsync(other, $"/api/Attendance/date/{Day}");
        var range = await RangeAsync(other, Day, Day);

        Assert.Equal(new[] { "tenant-b" }, Remarks(records));
        Assert.Equal(100m, range.HighestAttendancePercentage);
    }

    [Fact]
    public async Task Attendance_marked_today_is_found_by_its_plain_date()
    {
        await fixture.ResetAndSeedAsync();
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["warden-a"]);

        var before = HostelTimeZone.Today(TimeProvider.System);
        using var mark = await client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = fixture.Data.StudentA.StudentId, IsPresent = true, Remarks = "marked" });
        Assert.Equal(HttpStatusCode.OK, mark.StatusCode);

        var records = await ReadAsync(client, $"/api/Attendance/date/{before:yyyy-MM-dd}");

        Assert.Contains("marked", Remarks(records));
    }

    private sealed record TestContext(ApiFactory Factory, HttpClient Client) : IDisposable
    {
        public void Dispose()
        {
            Client.Dispose();
            Factory.Dispose();
        }
    }

    private async Task<TestContext> StartAsync(string connectionOptions = "")
    {
        await fixture.ResetAndSeedAsync();
        await SeedAsync(fixture.Data.TenantA.TenantId, fixture.Data.StudentA.StudentId,
            (Utc(2025, 12, 31), false, "before"),
            (Utc(2026, 1, 1), true, "first"),
            (Utc(2026, 1, 2), true, "after"));
        var second = await fixture.AddStudentAsync(fixture.Data.TenantA.TenantId);
        await SeedAsync(fixture.Data.TenantA.TenantId, second.StudentId,
            (Utc(2026, 1, 1).AddDays(1).AddMicroseconds(-1), true, "last"));
        await SeedAsync(fixture.Data.TenantB.TenantId, fixture.Data.StudentB.StudentId,
            (Utc(2026, 1, 1), true, "tenant-b"));

        var factory = new ApiFactory(fixture.ConnectionString + connectionOptions);
        var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        return new TestContext(factory, client);
    }

    private async Task SeedAsync(long tenantId, long studentId,
        params (DateTime Date, bool Present, string Remarks)[] rows)
    {
        await using var context = fixture.CreateDbContextForTenant(tenantId);
        context.Attendances.AddRange(rows.Select(row => new Attendance
        {
            TenantId = tenantId, StudentId = studentId, AttendanceDate = row.Date,
            IsPresent = row.Present, Remarks = row.Remarks, CreatedAt = DateTime.UtcNow
        }));
        await context.SaveChangesAsync();
    }

    private static DateTime Utc(int year, int month, int day) =>
        new(year, month, day, 0, 0, 0, DateTimeKind.Utc);

    private static string[] Remarks(IEnumerable<Attendance> records) =>
        records.Select(item => item.Remarks).Order(StringComparer.Ordinal).ToArray();

    private static Task<List<Attendance>> ReadAsync(HttpClient client, string url) =>
        DataAsync<List<Attendance>>(client, url);

    private static Task<AttendanceRangeAnalyticsDto> RangeAsync(HttpClient client, string from, string to) =>
        DataAsync<AttendanceRangeAnalyticsDto>(client,
            $"/api/Attendance/analytics/range?fromDate={from}&toDate={to}");

    private static async Task<T> DataAsync<T>(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url);
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url}: {(int)response.StatusCode} {content}");
        using var document = JsonDocument.Parse(content);
        var data = document.RootElement.EnumerateObject()
            .Single(item => item.Name.Equals("data", StringComparison.OrdinalIgnoreCase)).Value;
        return data.Deserialize<T>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
}
