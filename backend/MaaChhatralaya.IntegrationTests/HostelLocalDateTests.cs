using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>Attendance uses the hostel-local calendar date; timestamps stay in UTC.</summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class HostelLocalDateTests(PostgresFixture fixture)
{
    [Theory]
    [InlineData("2026-03-10T18:29:59Z", "Asia/Kolkata", "2026-03-10")]
    [InlineData("2026-03-10T18:30:00Z", "Asia/Kolkata", "2026-03-11")]
    [InlineData("2026-01-31T18:30:00Z", "Asia/Kolkata", "2026-02-01")]
    [InlineData("2026-12-31T18:30:00Z", "Asia/Kolkata", "2027-01-01")]
    [InlineData("2028-02-28T18:30:00Z", "Asia/Kolkata", "2028-02-29")]
    [InlineData("2027-01-01T07:59:59Z", "America/Los_Angeles", "2026-12-31")]
    [InlineData("2026-03-08T07:59:59Z", "America/Los_Angeles", "2026-03-07")] // before the spring change, UTC-8
    [InlineData("2026-03-09T07:00:00Z", "America/Los_Angeles", "2026-03-09")] // after it, UTC-7
    [InlineData("2026-11-02T07:59:59Z", "America/Los_Angeles", "2026-11-01")] // after the autumn change
    [InlineData("2026-03-10T23:00:00Z", "Etc/UTC", "2026-03-10")]
    public void Local_date_follows_the_zone(string instant, string zone, string expected)
    {
        var date = HostelTimeZone.LocalDate(DateTimeOffset.Parse(instant), zone);

        Assert.Equal(expected, date.ToString("yyyy-MM-dd"));
        Assert.Equal(DateTimeKind.Utc, date.Kind);
        Assert.Equal(TimeSpan.Zero, date.TimeOfDay);
    }

    [Theory]
    [InlineData("Asia/Kolkata", true)]
    [InlineData("America/Los_Angeles", true)]
    [InlineData("Etc/UTC", true)]
    [InlineData("UTC", true)]
    [InlineData("India Standard Time", false)]
    [InlineData("asia/kolkata", false)]
    [InlineData("utc", false)]
    [InlineData("Pacific Standard Time", false)]
    [InlineData("Asia/Nowhere", false)]
    [InlineData("+05:30", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(null, false)]
    public void Only_iana_identifiers_are_valid(string? id, bool valid) =>
        Assert.Equal(valid, HostelTimeZone.IsValidIanaId(id));

    [Theory]
    [InlineData("2026-12-31T18:29:59Z", "2026-12-31")]
    [InlineData("2026-12-31T18:30:00Z", "2027-01-01")]
    public async Task Marking_and_today_counts_use_the_india_date(string instant, string expected)
    {
        await ResetWithHostelAsync();
        var now = DateTimeOffset.Parse(instant);
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var configured = At(factory, now);
        using var warden = await ClientAsync(factory, configured, "warden-a");
        using var super = await ClientAsync(factory, configured, "superadmin-a");

        Assert.Equal(HttpStatusCode.OK, (await MarkAsync(warden)).StatusCode);

        await using (var verify = fixture.CreateDbContext())
        {
            var stored = await verify.Attendances.SingleAsync(item => item.Remarks == "local-date");
            Assert.Equal(expected, stored.AttendanceDate.ToString("yyyy-MM-dd"));
            Assert.Equal(TimeSpan.Zero, stored.AttendanceDate.TimeOfDay);
            Assert.Equal(now.UtcDateTime, stored.CreatedAt);
        }

        // Only the row just marked falls on the fixed "today"; tenant B's rows never count.
        foreach (var url in new[]
                 {
                     "/api/Attendance/analytics/summary", "/api/Dashboard/summary", "/api/Report/attendance"
                 })
        {
            var present = (await ReadAsync(super, url, "presentToday")).GetInt32();
            Assert.True(present == 1, $"{url} presentToday={present}");
        }

        var trend = await ReadAsync(warden, "/api/Attendance/analytics/monthly", "data");
        var dates = trend.EnumerateArray().Select(day => day.EnumerateObject()
            .Single(item => item.Name.Equals("date", StringComparison.OrdinalIgnoreCase))
            .Value.GetString()![..10]).ToList();
        // The default month is the India month, so the marked day is listed and no other month is.
        Assert.Contains(expected, dates);
        Assert.All(dates, date => Assert.StartsWith(expected[..7], date));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public async Task Marking_without_an_active_hostel_is_rejected_without_writes(bool? hostelActive)
    {
        await fixture.ResetAndSeedAsync();
        if (hostelActive is bool active)
        {
            await fixture.LinkBranchToHostelAsync(
                fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId, active);
        }
        // Another tenant's active hostel must not satisfy the rule.
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantB.TenantId, fixture.Data.StudentB.BranchId);
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var warden = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["warden-a"]);

        var response = await MarkAsync(warden);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("active hostel", await response.Content.ReadAsStringAsync());
        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.Attendances.IgnoreQueryFilters().AnyAsync(item => item.Remarks == "local-date"));
        Assert.False(await verify.AuditLogs.IgnoreQueryFilters().AnyAsync(item => item.ModuleName == "Attendance"));
    }

    private async Task ResetWithHostelAsync()
    {
        await fixture.ResetAndSeedAsync();
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
    }

    private static Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> At(
        ApiFactory factory, DateTimeOffset now) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedClock(now));
        }));

    private async Task<HttpClient> ClientAsync(
        ApiFactory factory,
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> configured,
        string username)
    {
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(factory.Services, fixture.Data.Users[username]);
        var client = configured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return client;
    }

    private Task<HttpResponseMessage> MarkAsync(HttpClient client) =>
        client.PostAsJsonAsync("/api/Attendance/mark", new
        {
            StudentId = fixture.Data.StudentA.StudentId, IsPresent = true, Remarks = "local-date"
        });

    // Finds the property at the top level or inside the response envelope's "data".
    private static async Task<JsonElement> ReadAsync(HttpClient client, string url, string name)
    {
        using var response = await client.GetAsync(url);
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url}: {(int)response.StatusCode} {content}");
        using var document = JsonDocument.Parse(content);
        static JsonElement? Find(JsonElement element, string key) => element.EnumerateObject()
            .Where(item => item.Name.Equals(key, StringComparison.OrdinalIgnoreCase))
            .Select(item => (JsonElement?)item.Value).FirstOrDefault();
        var found = Find(document.RootElement, name)
            ?? Find(Find(document.RootElement, "data")!.Value, name);
        return found!.Value.Clone();
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
