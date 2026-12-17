using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class HostelTimeZoneIntegrationTests(PostgresFixture fixture)
{
    private const string Kolkata = "Asia/Kolkata";
    private const string LosAngeles = "America/Los_Angeles";

    [Theory]
    [InlineData("admin-a")]
    [InlineData("superadmin-a")]
    public async Task Admins_change_the_zone_once_audited_and_omitting_it_keeps_it(string username)
    {
        var hostelId = await ResetWithHostelAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);
        Assert.Equal(Kolkata, await ZoneAsync(client, hostelId));

        await AssertPutAsync(client, hostelId, LosAngeles, HttpStatusCode.OK);
        Assert.Equal(LosAngeles, await ZoneAsync(client, hostelId));

        // Omitted, explicit null and unchanged values keep the zone and add no audit entry.
        using var omitted = await client.PutAsJsonAsync($"/api/Hostel/{hostelId}",
            new { HostelName = "Renamed", HostelCode = "RENAMED", Address = "y" });
        Assert.Equal(HttpStatusCode.OK, omitted.StatusCode);
        await AssertPutAsync(client, hostelId, null, HttpStatusCode.OK);
        await AssertPutAsync(client, hostelId, LosAngeles, HttpStatusCode.OK);

        Assert.Equal(LosAngeles, await ZoneAsync(client, hostelId));
        var audit = Assert.Single(await AuditsAsync());
        Assert.Equal(hostelId, audit.EntityId);
        Assert.Equal(fixture.Data.TenantA.TenantId, audit.TenantId);
        Assert.Equal(fixture.Data.Users[username].UserId, audit.UserId);
        Assert.Equal($"Hostel time zone changed from {Kolkata} to {LosAngeles}.", audit.Description);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Asia/Nowhere")]
    [InlineData("India Standard Time")]
    [InlineData("asia/kolkata")]
    [InlineData("+05:30")]
    public async Task Invalid_zones_are_rejected_with_400_and_change_nothing(string zone)
    {
        var hostelId = await ResetWithHostelAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);

        await AssertPutAsync(client, hostelId, zone, HttpStatusCode.BadRequest);
        using var create = await PostAsync(client, "BAD", zone);

        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal(Kolkata, await ZoneAsync(client, hostelId));
        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.Hostels.IgnoreQueryFilters().AnyAsync(item => item.HostelCode == "BAD"));
        Assert.Empty(await AuditsAsync());
    }

    [Theory]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("superadmin-b", HttpStatusCode.NotFound)]
    public async Task Other_roles_and_other_tenants_cannot_change_the_zone(string username, HttpStatusCode expected)
    {
        var hostelId = await ResetWithHostelAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users[username]);

        await AssertPutAsync(client, hostelId, LosAngeles, expected);

        await using var verify = fixture.CreateDbContext();
        Assert.Equal(Kolkata, (await verify.Hostels.IgnoreQueryFilters()
            .SingleAsync(item => item.HostelId == hostelId)).TimeZone);
        Assert.Empty(await AuditsAsync());
    }

    [Theory]
    [InlineData("DEFAULTED", null, Kolkata, 0)]
    [InlineData("WESTERN", LosAngeles, LosAngeles, 1)]
    public async Task Created_hostels_take_the_given_zone_or_the_default(
        string code, string? zone, string expected, int audits)
    {
        await fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-a"]);

        using var response = await PostAsync(client, code, zone);

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        await using var verify = fixture.CreateDbContext();
        var hostel = await verify.Hostels.IgnoreQueryFilters().SingleAsync(item => item.HostelCode == code);
        Assert.Equal(expected, hostel.TimeZone);
        Assert.Equal(audits, (await AuditsAsync()).Count);
    }

    [Fact]
    public async Task Each_hostel_uses_its_own_date_and_today_counts_add_them_up()
    {
        // 00:30 on 11 June in India; still 10 June in Los Angeles.
        var now = DateTimeOffset.Parse("2026-06-10T19:00:00Z");
        var indiaHostel = await ResetWithHostelAsync();
        var tenantId = fixture.Data.TenantA.TenantId;
        var westStudent = await AddStudentAsync(tenantId);
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var configured = At(factory, now);
        using var admin = await ClientAsync(factory, configured, "superadmin-a");
        await AssertPutAsync(admin, await HostelOfAsync(westStudent), LosAngeles, HttpStatusCode.OK);

        await MarkAsync(admin, fixture.Data.StudentA.StudentId);
        await MarkAsync(admin, westStudent);

        Assert.Equal("2026-06-11", await MarkedDateAsync(fixture.Data.StudentA.StudentId));
        Assert.Equal("2026-06-10", await MarkedDateAsync(westStudent));
        await AssertPresentTodayAsync(admin, 2);

        // A zone change leaves stored dates alone; only "today" moves with it.
        await AssertPutAsync(admin, indiaHostel, LosAngeles, HttpStatusCode.OK);
        Assert.Equal("2026-06-11", await MarkedDateAsync(fixture.Data.StudentA.StudentId));
        await AssertPresentTodayAsync(admin, 1);
    }

    [Theory]
    [InlineData(LosAngeles, "2026-12")]
    [InlineData(Kolkata, "2027-01")]
    public async Task Monthly_default_follows_the_zone_the_hostels_share(string zone, string month)
    {
        var hostelId = await ResetWithHostelAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var configured = At(factory, DateTimeOffset.Parse("2027-01-01T03:00:00Z"));
        using var admin = await ClientAsync(factory, configured, "superadmin-a");
        await AssertPutAsync(admin, hostelId, zone, HttpStatusCode.OK);
        await MarkAsync(admin, fixture.Data.StudentA.StudentId);

        var trend = await GetAsync(admin, "/api/Attendance/analytics/monthly");

        var dates = Property(trend, "data").EnumerateArray()
            .Select(day => Property(day, "date").GetString()![..7]).ToList();
        Assert.NotEmpty(dates);
        Assert.All(dates, date => Assert.Equal(month, date));
    }

    [Fact]
    public async Task Migration_gives_existing_hostels_the_default_and_rolls_back()
    {
        const string previous = "20261217055901_AddAssignedAmountCheckConstraint";
        var databaseName = $"hostel_time_zone_{Guid.NewGuid():N}";
        await ExecuteAsync(fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = databaseName, Pooling = false
        }.ConnectionString;
        try
        {
            await using var context = new HostelDbContext(
                new DbContextOptionsBuilder<HostelDbContext>().UseNpgsql(connectionString).Options);
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync(previous);
            await ExecuteAsync(connectionString, """
                INSERT INTO tenants
                    ("TenantId", "OrganizationName", "TenantCode", "BusinessMode",
                     "FlatModeEnabled", "IsActive", "CreatedAt", "UpdatedAt")
                    VALUES (1, 't', 't', 'Hostel', FALSE, TRUE, now(), now());
                INSERT INTO "Hostels" ("TenantId","HostelName","HostelCode","Address","IsActive","CreatedAt")
                    VALUES (1, 'Existing', 'OLD', 'x', TRUE, now());
                """);

            await migrator.MigrateAsync();
            Assert.Equal(Kolkata, (await context.Hostels.IgnoreQueryFilters().SingleAsync()).TimeZone);

            await migrator.MigrateAsync(previous);
            Assert.Equal(0L, await ScalarAsync(connectionString, """
                SELECT count(*) FROM information_schema.columns
                WHERE table_name = 'Hostels' AND column_name = 'TimeZone'
                """));
            Assert.Equal(1L, await ScalarAsync(connectionString, """SELECT count(*) FROM "Hostels" """));
        }
        finally
        {
            await ExecuteAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    private async Task<long> ResetWithHostelAsync()
    {
        await fixture.ResetAndSeedAsync();
        return await fixture.LinkBranchToHostelAsync(
            fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
    }

    private async Task<long> AddStudentAsync(long tenantId)
    {
        var (studentId, branchId) = await fixture.AddStudentAsync(tenantId);
        await fixture.LinkBranchToHostelAsync(tenantId, branchId);
        return studentId;
    }

    private async Task<long> HostelOfAsync(long studentId)
    {
        await using var context = fixture.CreateDbContext();
        var branchId = (await context.Students.IgnoreQueryFilters()
            .SingleAsync(item => item.StudentId == studentId)).BranchId;
        return (await context.Branches.IgnoreQueryFilters()
            .SingleAsync(item => item.BranchId == branchId)).HostelId!.Value;
    }

    private async Task<string> MarkedDateAsync(long studentId)
    {
        await using var context = fixture.CreateDbContext();
        var record = await context.Attendances.IgnoreQueryFilters()
            .SingleAsync(item => item.StudentId == studentId && item.Remarks == "zone");
        return record.AttendanceDate.ToString("yyyy-MM-dd");
    }

    private async Task<List<AuditLog>> AuditsAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.AuditLogs.IgnoreQueryFilters()
            .Where(item => item.ModuleName == "Hostel" && item.ActionName == "TimeZone").ToListAsync();
    }

    private static async Task MarkAsync(HttpClient client, long studentId)
    {
        using var response = await client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = studentId, IsPresent = true, Remarks = "zone" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task AssertPresentTodayAsync(HttpClient client, int expected)
    {
        foreach (var url in new[]
                 {
                     "/api/Attendance/analytics/summary", "/api/Dashboard/summary", "/api/Report/attendance"
                 })
        {
            var root = await GetAsync(client, url);
            var holder = root.EnumerateObject().Any(item =>
                item.Name.Equals("data", StringComparison.OrdinalIgnoreCase)) ? Property(root, "data") : root;
            var actual = Property(holder, "presentToday").GetInt32();
            Assert.True(actual == expected, $"{url}: presentToday={actual}, expected {expected}");
        }
    }

    private static async Task AssertPutAsync(
        HttpClient client, long hostelId, string? zone, HttpStatusCode expected)
    {
        using var response = await client.PutAsJsonAsync($"/api/Hostel/{hostelId}",
            new { HostelName = $"Hostel {hostelId}", HostelCode = $"H-{hostelId}", Address = "x", TimeZone = zone });
        Assert.Equal(expected, response.StatusCode);
    }

    private Task<HttpResponseMessage> PostAsync(HttpClient client, string code, string? zone) =>
        client.PostAsJsonAsync("/api/Hostel", new
        {
            fixture.Data.TenantA.TenantId, HostelName = $"Created {code}", HostelCode = code,
            Address = "x", TimeZone = zone
        });

    private static async Task<string?> ZoneAsync(HttpClient client, long hostelId) =>
        Property(await GetAsync(client, $"/api/Hostel/{hostelId}"), "timeZone").GetString();

    private static async Task<JsonElement> GetAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url);
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url}: {(int)response.StatusCode} {content}");
        using var document = JsonDocument.Parse(content);
        return document.RootElement.Clone();
    }

    private static JsonElement Property(JsonElement element, string name) => element.EnumerateObject()
        .Single(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;

    private static WebApplicationFactory<Program> At(ApiFactory factory, DateTimeOffset now) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedClock(now));
        }));

    private async Task<HttpClient> ClientAsync(
        ApiFactory factory, WebApplicationFactory<Program> configured, string username)
    {
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(factory.Services, fixture.Data.Users[username]);
        var client = configured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return client;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<long> ScalarAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
