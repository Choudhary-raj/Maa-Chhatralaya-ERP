using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using MaaChhatralaya.Persistence.Repositories;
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

/// <summary>A student has at most one attendance record per hostel-local calendar date.</summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class AttendanceUniquenessIntegrationTests(PostgresFixture fixture)
{
    private const string Index = "UX_Attendances_TenantId_StudentId_Date";
    private const string Remarks = "unique";

    [Fact]
    public async Task Second_mark_on_the_same_day_is_rejected_and_changes_nothing()
    {
        await using var app = await StartAsync("2026-06-10T04:00:00Z");
        var student = fixture.Data.StudentA.StudentId;
        await AssertMarkAsync(app.Client, student, true, HttpStatusCode.OK);
        var original = Assert.Single(await RowsAsync(student));
        app.Clock.Now = app.Clock.Now.AddHours(6);

        var body = await AssertMarkAsync(app.Client, student, false, HttpStatusCode.Conflict);

        Assert.Contains("already been marked", body);
        var kept = Assert.Single(await RowsAsync(student));
        Assert.Equal(original.AttendanceId, kept.AttendanceId);
        Assert.True(kept.IsPresent);
        Assert.Equal(original.CreatedAt, kept.CreatedAt);
        Assert.Equal(1, await AuditCountAsync());
        using var summary = JsonDocument.Parse(
            await app.Client.GetStringAsync("/api/Attendance/analytics/summary"));
        Assert.Equal(1, summary.RootElement.GetProperty("data").GetProperty("presentToday").GetInt32());
    }

    [Fact]
    public async Task Other_students_other_days_and_other_tenants_are_allowed()
    {
        await using var app = await StartAsync("2026-06-10T04:00:00Z");
        var first = fixture.Data.StudentA.StudentId;
        var second = await AddLinkedStudentAsync();

        await AssertMarkAsync(app.Client, first, true, HttpStatusCode.OK);
        await AssertMarkAsync(app.Client, second, true, HttpStatusCode.OK);
        using var otherTenant = await ClientAsync(app.Factory, app.Configured, "superadmin-b");
        await AssertMarkAsync(otherTenant, fixture.Data.StudentB.StudentId, true, HttpStatusCode.OK);
        // Another tenant's student stays invisible rather than looking like a duplicate.
        await AssertMarkAsync(otherTenant, first, true, HttpStatusCode.NotFound);
        app.Clock.Now = app.Clock.Now.AddDays(1);
        await AssertMarkAsync(app.Client, first, true, HttpStatusCode.OK);

        Assert.Equal(2, (await RowsAsync(first)).Count);
        Assert.Single(await RowsAsync(second));
        Assert.Single(await RowsAsync(fixture.Data.StudentB.StudentId));
    }

    [Fact]
    public async Task The_day_is_the_hostel_local_day()
    {
        // 16:30 on 10 June in India and 23:00 the same day in Auckland.
        await using var app = await StartAsync("2026-06-10T11:00:00Z");
        var india = fixture.Data.StudentA.StudentId;
        var auckland = await AddLinkedStudentAsync("Pacific/Auckland");
        await AssertMarkAsync(app.Client, india, true, HttpStatusCode.OK);
        await AssertMarkAsync(app.Client, auckland, true, HttpStatusCode.OK);

        // Two hours later it is still 10 June in India but 11 June in Auckland.
        app.Clock.Now = app.Clock.Now.AddHours(2);

        await AssertMarkAsync(app.Client, india, true, HttpStatusCode.Conflict);
        await AssertMarkAsync(app.Client, auckland, true, HttpStatusCode.OK);
        Assert.Equal(new[] { 10, 11 }, (await RowsAsync(auckland)).Select(row => row.AttendanceDate.Day).Order());
    }

    [Fact]
    public async Task Simultaneous_requests_create_one_record_and_one_audit_entry()
    {
        await using var app = await StartAsync("2026-06-10T04:00:00Z");
        var student = fixture.Data.StudentA.StudentId;

        var statuses = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            using var response = await PostAsync(app.Client, student, true);
            return response.StatusCode;
        }));

        Assert.Single(statuses, status => status == HttpStatusCode.OK);
        Assert.Equal(7, statuses.Count(status => status == HttpStatusCode.Conflict));
        Assert.Single(await RowsAsync(student));
        Assert.Equal(1, await AuditCountAsync());
    }

    [Fact]
    public async Task Database_rejects_a_duplicate_that_passed_the_service_check()
    {
        await fixture.ResetAndSeedAsync();
        var tenantId = fixture.Data.TenantA.TenantId;
        var student = fixture.Data.StudentA.StudentId;
        await fixture.ClearAttendanceAsync(student);
        var day = new DateTime(2026, 6, 10, 0, 0, 0, DateTimeKind.Utc);
        Attendance Record(DateTime date) => new()
        {
            TenantId = tenantId, StudentId = student, AttendanceDate = date,
            IsPresent = true, Remarks = Remarks, CreatedAt = day
        };
        await using var winner = fixture.CreateDbContextForTenant(tenantId);
        await using var loser = fixture.CreateDbContextForTenant(tenantId);
        IAttendanceRepository first = new AttendanceRepository(winner);
        IAttendanceRepository second = new AttendanceRepository(loser);
        await first.AddAsync(Record(day));
        // A different time of day is still the same date.
        await second.AddAsync(Record(day.AddHours(23)));
        await first.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(second.SaveChangesAsync);

        Assert.Equal(IAttendanceRepository.DuplicateMessage, exception.Message);
        Assert.Single(await RowsAsync(student));
    }

    [Fact]
    public async Task Migration_keeps_compatible_rows_refuses_duplicates_and_rolls_back()
    {
        const string previous = "20261217153503_AddHostelTimeZone";
        var databaseName = $"attendance_unique_{Guid.NewGuid():N}";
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
            const string insert = """
                INSERT INTO "Attendances"
                    ("TenantId", "StudentId", "AttendanceDate", "IsPresent", "Remarks", "CreatedAt")
                VALUES
                """;
            await ExecuteAsync(connectionString, insert + """
                 (1, 1, '2026-06-10T00:00:00Z', TRUE, 'kept', now()),
                 (1, 1, '2026-06-10T12:00:00Z', FALSE, 'duplicate', now())
                """);

            var refused = await Assert.ThrowsAsync<PostgresException>(() => migrator.MigrateAsync());
            Assert.Equal(PostgresErrorCodes.UniqueViolation, refused.SqlState);
            Assert.Equal(2L, await CountAsync(connectionString, "SELECT count(*) FROM \"Attendances\""));
            Assert.Equal(0L, await IndexCountAsync(connectionString));

            // Only the test removes a row; the migration never does.
            await ExecuteAsync(connectionString, "DELETE FROM \"Attendances\" WHERE \"Remarks\" = 'duplicate'");
            await migrator.MigrateAsync();
            Assert.Equal(1L, await IndexCountAsync(connectionString));
            Assert.Equal(1L, await CountAsync(connectionString, "SELECT count(*) FROM \"Attendances\""));

            await migrator.MigrateAsync(previous);
            Assert.Equal(0L, await IndexCountAsync(connectionString));
            Assert.Equal(1L, await CountAsync(connectionString, "SELECT count(*) FROM \"Attendances\""));
        }
        finally
        {
            await ExecuteAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    private sealed class MutableClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed record App(
        ApiFactory Factory, WebApplicationFactory<Program> Configured, HttpClient Client, MutableClock Clock)
        : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await Configured.DisposeAsync();
            Factory.Dispose();
        }
    }

    private async Task<App> StartAsync(string instant)
    {
        await fixture.ResetAndSeedAsync();
        await fixture.LinkBranchToHostelAsync(
            fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
        await fixture.LinkBranchToHostelAsync(
            fixture.Data.TenantB.TenantId, fixture.Data.StudentB.BranchId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentB.StudentId);
        var clock = new MutableClock { Now = DateTimeOffset.Parse(instant) };
        var factory = new ApiFactory(fixture.ConnectionString);
        var configured = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(clock);
        }));
        var client = await ClientAsync(factory, configured, "superadmin-a");
        return new App(factory, configured, client, clock);
    }

    private async Task<HttpClient> ClientAsync(
        ApiFactory factory, WebApplicationFactory<Program> configured, string username)
    {
        var token = await TestJwtTokenFactory.CreateAccessTokenAsync(factory.Services, fixture.Data.Users[username]);
        var client = configured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return client;
    }

    private async Task<long> AddLinkedStudentAsync(string? zone = null)
    {
        var tenantId = fixture.Data.TenantA.TenantId;
        var (studentId, branchId) = await fixture.AddStudentAsync(tenantId);
        var hostelId = await fixture.LinkBranchToHostelAsync(tenantId, branchId);
        if (zone is not null)
        {
            await using var context = fixture.CreateDbContext();
            await context.Hostels.IgnoreQueryFilters().Where(item => item.HostelId == hostelId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.TimeZone, zone));
        }

        return studentId;
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, long studentId, bool present) =>
        client.PostAsJsonAsync("/api/Attendance/mark",
            new { StudentId = studentId, IsPresent = present, Remarks });

    private static async Task<string> AssertMarkAsync(
        HttpClient client, long studentId, bool present, HttpStatusCode expected)
    {
        using var response = await PostAsync(client, studentId, present);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{(int)response.StatusCode} {body}");
        return body;
    }

    private async Task<List<Attendance>> RowsAsync(long studentId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Attendances.IgnoreQueryFilters()
            .Where(item => item.StudentId == studentId && item.Remarks == Remarks).ToListAsync();
    }

    private async Task<int> AuditCountAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.AuditLogs.IgnoreQueryFilters()
            .CountAsync(item => item.ModuleName == "Attendance" && item.ActionName == "Mark");
    }

    private static Task<long> IndexCountAsync(string connectionString) =>
        CountAsync(connectionString, $"SELECT count(*) FROM pg_indexes WHERE indexname = '{Index}'");

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<long> CountAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }
}
