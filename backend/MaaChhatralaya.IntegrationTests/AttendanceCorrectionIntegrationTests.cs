using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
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

/// <summary>Only ADMIN and SUPER_ADMIN correct attendance, and every change is kept.</summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class AttendanceCorrectionIntegrationTests(PostgresFixture fixture)
{
    private const string Marked = "2026-06-10T04:00:00Z";
    private static readonly DateTime Day = new(2026, 6, 10, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("superadmin-a")]
    [InlineData("admin-a")]
    public async Task Owner_roles_correct_and_the_old_values_are_kept(string username)
    {
        await using var app = await StartAsync();
        var original = await RowAsync();
        app.Clock.Now = app.Clock.Now.AddDays(400);
        using var client = await app.ClientAsync(fixture, username);

        // Fields other than IsPresent and Remarks are ignored.
        using var response = await client.PostAsJsonAsync(Url(original.AttendanceId), new
        {
            IsPresent = false, Remarks = "left early", Reason = "  Marked wrongly  ", ExpectedVersion = 0,
            StudentId = 999, AttendanceDate = "2030-01-01", CreatedAt = "2030-01-01T00:00:00Z"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var row = await RowAsync();
        Assert.False(row.IsPresent);
        Assert.Equal("left early", row.Remarks);
        Assert.Equal(1, row.Version);
        Assert.Equal(original.StudentId, row.StudentId);
        Assert.Equal(original.AttendanceDate, row.AttendanceDate);
        Assert.Equal(original.CreatedAt, row.CreatedAt);

        var history = Assert.Single(await HistoryAsync());
        Assert.True(history.OldIsPresent);
        Assert.False(history.NewIsPresent);
        Assert.Equal("first", history.OldRemarks);
        Assert.Equal("left early", history.NewRemarks);
        Assert.Equal("Marked wrongly", history.Reason);
        Assert.Equal(fixture.Data.Users[username].UserId, history.CorrectedByUserId);
        Assert.Equal(app.Clock.Now.UtcDateTime, history.CorrectedAtUtc);
        Assert.Equal(app.HostelId, history.HostelIdAtCorrection);
        Assert.Equal("Asia/Kolkata", history.TimeZoneAtCorrection);
        var audit = Assert.Single(await AuditsAsync());
        Assert.Equal(fixture.Data.Users[username].UserId, audit.UserId);
        Assert.Contains("Marked wrongly", audit.Description);

        using var listed = JsonDocument.Parse(await client.GetStringAsync(Url(original.AttendanceId)));
        Assert.Equal(1, listed.RootElement.GetProperty("data").GetArrayLength());
    }

    [Fact]
    public async Task Repeated_corrections_form_a_chain_and_omitted_remarks_are_kept()
    {
        await using var app = await StartAsync();
        var id = (await RowAsync()).AttendanceId;
        await AssertCorrectAsync(app.Client, id, false, 0, HttpStatusCode.OK);
        await AssertCorrectAsync(app.Client, id, true, 1, HttpStatusCode.OK);

        var history = await HistoryAsync();
        Assert.Equal(new[] { 1, 2 }, history.Select(item => item.Version));
        Assert.All(history, item => Assert.Equal("first", item.NewRemarks));
        Assert.Equal(history[0].NewIsPresent, history[1].OldIsPresent);
    }

    [Theory]
    [InlineData("warden-a", true)]
    [InlineData("accountant-a", true)]
    [InlineData("student-a", true)]
    [InlineData("warden-a", false)]
    [InlineData("accountant-a", false)]
    [InlineData("student-a", false)]
    public async Task Other_system_roles_are_forbidden(string username, bool ownerGrants)
    {
        await using var app = await StartAsync(grant: ownerGrants);
        var id = (await RowAsync()).AttendanceId;
        using var client = await app.ClientAsync(fixture, username);

        await AssertCorrectAsync(client, id, false, 0, HttpStatusCode.Forbidden);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url(id))).StatusCode);
        await AssertUntouchedAsync();
    }

    [Fact]
    public async Task A_delegated_custom_role_is_forbidden_even_with_both_permissions()
    {
        await using var app = await StartAsync();
        var id = (await RowAsync()).AttendanceId;
        var staff = await ReassignWardenAsync(
            "SHIFT_LEAD", fixture.Data.TenantA.TenantId, isSystem: false, grant: true);

        using var client = await app.ClientForAsync(staff);

        await AssertCorrectAsync(client, id, false, 0, HttpStatusCode.Forbidden);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Url(id))).StatusCode);
        await AssertUntouchedAsync();
    }

    [Theory]
    [InlineData("superadmin-a")]
    [InlineData("admin-a")]
    public async Task Owner_roles_created_without_grant_rows_can_correct(string username)
    {
        // The state of a built-in role inserted after the migration ran: no grant rows at all.
        await using var app = await StartAsync(grant: false);
        var id = (await RowAsync()).AttendanceId;
        await using (var context = fixture.CreateDbContext())
        {
            Assert.False(await context.RolePermissionGrants.AnyAsync(
                item => item.PermissionCode.StartsWith("attendance.correct")));
        }
        using var client = await app.ClientAsync(fixture, username);

        await AssertCorrectAsync(client, id, false, 0, HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Url(id))).StatusCode);

        using var other = await app.ClientAsync(fixture, "superadmin-b");
        await AssertCorrectAsync(other, id, true, 1, HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(Url(id))).StatusCode);
        Assert.Single(await HistoryAsync());
    }

    [Theory]
    [InlineData("ADMIN", true, true)]
    [InlineData("SUPER_ADMIN", true, true)]
    [InlineData("ADMIN", false, false)]
    [InlineData("SUPER_ADMIN", false, false)]
    public async Task A_role_that_only_looks_built_in_holds_no_permission(
        string roleCode, bool tenantScoped, bool isSystem)
    {
        await fixture.ResetAndSeedAsync();
        var staff = await ReassignWardenAsync(roleCode, tenantScoped ? fixture.Data.TenantA.TenantId : null,
            isSystem, grant: false);
        await using var context = fixture.CreateDbContext();
        IRolePermissionRepository permissions = new RolePermissionRepository(context);

        foreach (var code in Codes)
        {
            Assert.False(await permissions.IsGrantedAsync(staff.UserId, staff.TenantId, staff.RoleId, code));
        }
    }

    [Theory]
    [InlineData("superadmin-a", true, true)]
    [InlineData("superadmin-a", false, true)]
    [InlineData("admin-a", true, true)]
    [InlineData("admin-a", false, true)]
    [InlineData("warden-a", true, false)]
    [InlineData("accountant-a", true, false)]
    [InlineData("student-a", true, false)]
    public async Task The_listing_matches_what_the_endpoints_allow(string username, bool ownerRows, bool allowed)
    {
        await using var app = await StartAsync(grant: ownerRows);
        var user = fixture.Data.Users[username];
        // A stray grant row on a non-owner role must not appear as usable.
        if (!allowed)
        {
            await using var context = fixture.CreateDbContext();
            context.RolePermissionGrants.AddRange(Codes.Select(code => new RolePermissionGrant
            {
                RoleId = user.RoleId, PermissionCode = code
            }));
            await context.SaveChangesAsync();
        }
        var id = (await RowAsync()).AttendanceId;
        using var client = await app.ClientAsync(fixture, username);

        var listed = await ListedAsync(client, "/api/rbac/me/permissions");

        foreach (var code in Codes)
        {
            Assert.Equal(allowed, listed.Contains(code));
        }
        Assert.Equal(allowed ? HttpStatusCode.OK : HttpStatusCode.Forbidden,
            (await client.GetAsync(Url(id))).StatusCode);
        await AssertCorrectAsync(client, id, false, 0, allowed ? HttpStatusCode.OK : HttpStatusCode.Forbidden);
        // Every other permission is listed exactly as stored. staff.view is the other built-in owner
        // permission: it is listed from the role, never from a row, and has its own tests.
        await using var verify = fixture.CreateDbContext();
        var stored = await verify.RolePermissionGrants
            .Where(item => item.RoleId == user.RoleId && !item.PermissionCode.StartsWith("attendance.correct") &&
                item.PermissionCode != PermissionCodes.ViewStaff)
            .Select(item => item.PermissionCode).OrderBy(code => code).ToListAsync();
        Assert.Equal(stored, listed.Where(code => !Codes.Contains(code) && code != PermissionCodes.ViewStaff)
            .Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Role_and_user_listings_add_the_permissions_only_where_they_apply()
    {
        await using var app = await StartAsync(grant: false);
        var users = fixture.Data.Users;
        foreach (var (username, owner) in new[] { ("superadmin-a", true), ("admin-a", true), ("warden-a", false) })
        {
            foreach (var url in new[]
            {
                $"/api/rbac/roles/{users[username].RoleId}/permissions",
                $"/api/rbac/users/{users[username].UserId}/permissions"
            })
            {
                var listed = await ListedAsync(app.Client, url);
                Assert.All(Codes, code => Assert.Equal(owner, listed.Contains(code)));
            }
        }

        // Another tenant cannot read the listing.
        using var other = await app.ClientAsync(fixture, "superadmin-b");
        Assert.Equal(HttpStatusCode.NotFound,
            (await other.GetAsync($"/api/rbac/users/{users["admin-a"].UserId}/permissions")).StatusCode);

        // An inactive owner cannot use them, so they are not listed.
        await using (var context = fixture.CreateDbContext())
        {
            await context.Users.IgnoreQueryFilters().Where(item => item.UserId == users["admin-a"].UserId)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
        }
        var inactive = await ListedAsync(app.Client, $"/api/rbac/users/{users["admin-a"].UserId}/permissions");
        Assert.DoesNotContain(inactive, code => Codes.Contains(code));
    }

    [Theory]
    [InlineData("SHIFT_LEAD", true, false)]
    [InlineData("ADMIN", true, true)]
    [InlineData("SUPER_ADMIN", false, false)]
    public async Task Custom_and_look_alike_roles_do_not_list_them_as_usable(
        string roleCode, bool tenantScoped, bool isSystem)
    {
        await using var app = await StartAsync();
        var staff = await ReassignWardenAsync(roleCode, tenantScoped ? fixture.Data.TenantA.TenantId : null,
            isSystem, grant: true);

        var listed = await ListedAsync(app.Client, $"/api/rbac/users/{staff.UserId}/permissions");

        Assert.DoesNotContain(listed, code => Codes.Contains(code));
    }

    [Fact]
    public async Task The_built_in_rule_covers_only_the_attendance_correction_permissions()
    {
        await fixture.ResetAndSeedAsync();
        await using var context = fixture.CreateDbContext();
        IRolePermissionRepository permissions = new RolePermissionRepository(context);
        var admin = fixture.Data.Users["admin-a"];
        Task<bool> Granted(string code, long? tenantId = null) =>
            permissions.IsGrantedAsync(admin.UserId, tenantId ?? admin.TenantId, admin.RoleId, code);

        Assert.True(await Granted(PermissionCodes.CorrectAttendance));
        Assert.True(await Granted(PermissionCodes.ViewAttendanceCorrections));
        // No grant row, so these stay refused.
        Assert.False(await Granted(PermissionCodes.CreateWing));
        Assert.False(await Granted("attendance.delete"));
        // The user still has to belong to the tenant and be active.
        Assert.False(await Granted(PermissionCodes.CorrectAttendance, fixture.Data.TenantB.TenantId));
        await context.Users.IgnoreQueryFilters().Where(item => item.UserId == admin.UserId)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
        Assert.False(await Granted(PermissionCodes.CorrectAttendance));
    }

    [Fact]
    public async Task An_anonymous_caller_is_refused()
    {
        await using var app = await StartAsync();
        using var anonymous = app.Configured.CreateClient();

        await AssertCorrectAsync(anonymous, (await RowAsync()).AttendanceId, false, 0, HttpStatusCode.Unauthorized);
        await AssertUntouchedAsync();
    }

    [Fact]
    public async Task Another_tenants_record_is_not_found()
    {
        await using var app = await StartAsync();
        var id = (await RowAsync()).AttendanceId;
        using var other = await app.ClientAsync(fixture, "superadmin-b");

        await AssertCorrectAsync(other, id, false, 0, HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(Url(id))).StatusCode);
        await AssertUntouchedAsync();
    }

    [Fact]
    public async Task Invalid_and_unchanging_requests_are_rejected()
    {
        await using var app = await StartAsync();
        var id = (await RowAsync()).AttendanceId;
        object[] bodies =
        [
            new { IsPresent = false, ExpectedVersion = 0 },
            new { IsPresent = false, Reason = "   ", ExpectedVersion = 0 },
            new { IsPresent = false, Reason = new string('x', 501), ExpectedVersion = 0 },
            new { Reason = "no status", ExpectedVersion = 0 },
            new { IsPresent = false, Reason = "no version" },
            new { IsPresent = false, Remarks = new string('x', 1001), Reason = "long", ExpectedVersion = 0 },
            new { IsPresent = true, Remarks = "first", Reason = "no change", ExpectedVersion = 0 }
        ];

        foreach (var body in bodies)
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await app.Client.PostAsJsonAsync(Url(id), body)).StatusCode);
        }

        await AssertUntouchedAsync();
    }

    [Fact]
    public async Task A_stale_version_conflicts()
    {
        await using var app = await StartAsync();
        var id = (await RowAsync()).AttendanceId;
        await AssertCorrectAsync(app.Client, id, false, 0, HttpStatusCode.OK);

        await AssertCorrectAsync(app.Client, id, true, 0, HttpStatusCode.Conflict);

        Assert.False((await RowAsync()).IsPresent);
        Assert.Single(await HistoryAsync());
        Assert.Single(await AuditsAsync());
    }

    [Fact]
    public async Task Simultaneous_corrections_apply_exactly_once()
    {
        await using var app = await StartAsync();
        var id = (await RowAsync()).AttendanceId;

        var statuses = await Task.WhenAll(Enumerable.Range(0, 8).Select(async number =>
        {
            using var response = await app.Client.PostAsJsonAsync(Url(id),
                new { IsPresent = false, Reason = $"request {number}", ExpectedVersion = 0 });
            return response.StatusCode;
        }));

        Assert.Single(statuses, status => status == HttpStatusCode.OK);
        Assert.Equal(7, statuses.Count(status => status == HttpStatusCode.Conflict));
        Assert.Single(await HistoryAsync());
        Assert.Single(await AuditsAsync());
    }

    [Fact]
    public async Task The_database_version_check_stops_a_writer_that_read_old_data()
    {
        await using var app = await StartAsync();
        var tenantId = fixture.Data.TenantA.TenantId;
        var id = (await RowAsync()).AttendanceId;
        await using var winner = fixture.CreateDbContextForTenant(tenantId);
        await using var loser = fixture.CreateDbContextForTenant(tenantId);
        IAttendanceRepository first = new AttendanceRepository(winner);
        IAttendanceRepository second = new AttendanceRepository(loser);
        var a = (await first.GetByIdAsync(id, tenantId))!;
        var b = (await second.GetByIdAsync(id, tenantId))!;
        (a.IsPresent, a.Version) = (false, 1);
        (b.Remarks, b.Version) = ("late writer", 1);
        await first.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(second.SaveChangesAsync);

        Assert.Equal(IAttendanceRepository.VersionConflictMessage, exception.Message);
        Assert.Equal("first", (await RowAsync()).Remarks);
    }

    [Fact]
    public async Task An_audit_failure_rolls_back_the_change_and_the_history()
    {
        await using var app = await StartAsync();
        var id = (await RowAsync()).AttendanceId;
        await using var failing = app.Configured.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IAuditLogService>();
            services.AddScoped<IAuditLogService, FailingAudit>();
        }));
        using var client = failing.CreateClient();
        client.DefaultRequestHeaders.Authorization = app.Client.DefaultRequestHeaders.Authorization;

        await AssertCorrectAsync(client, id, false, 0, HttpStatusCode.InternalServerError);

        await AssertUntouchedAsync();
    }

    [Fact]
    public async Task Analytics_use_the_corrected_status_and_the_day_stays_unique()
    {
        await using var app = await StartAsync();
        var id = (await RowAsync()).AttendanceId;
        Assert.Equal(1, await PresentTodayAsync(app.Client, "/api/Attendance/analytics/summary"));

        await AssertCorrectAsync(app.Client, id, false, 0, HttpStatusCode.OK);

        Assert.Equal(0, await PresentTodayAsync(app.Client, "/api/Attendance/analytics/summary"));
        Assert.Equal(0, await PresentTodayAsync(app.Client, "/api/Dashboard/summary"));
        using var range = JsonDocument.Parse(await app.Client.GetStringAsync(
            "/api/Attendance/analytics/range?fromDate=2026-06-10&toDate=2026-06-10"));
        Assert.Equal(0m, range.RootElement.GetProperty("data").GetProperty("averageAttendancePercentage").GetDecimal());
        using var monthly = JsonDocument.Parse(
            await app.Client.GetStringAsync("/api/Attendance/analytics/monthly?month=6&year=2026"));
        var day = Assert.Single(monthly.RootElement.GetProperty("data").EnumerateArray().ToList());
        Assert.Equal(0m, day.GetProperty("attendancePercentage").GetDecimal());

        using var duplicate = await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { fixture.Data.StudentA.StudentId, IsPresent = true, Remarks = "again" });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Old_records_stay_on_their_date_after_the_hostel_changes(bool unlinked)
    {
        // 23:30 on 10 June in India.
        await using var app = await StartAsync("2026-06-10T18:00:00Z");
        var id = (await RowAsync()).AttendanceId;
        await using (var context = fixture.CreateDbContext())
        {
            await context.Hostels.IgnoreQueryFilters().Where(item => item.HostelId == app.HostelId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(item => item.TimeZone, "Pacific/Auckland")
                    .SetProperty(item => item.IsActive, false));
            if (unlinked)
            {
                await context.Branches.IgnoreQueryFilters()
                    .Where(item => item.BranchId == fixture.Data.StudentA.BranchId)
                    .ExecuteUpdateAsync(set => set.SetProperty(item => item.HostelId, (long?)null));
            }
        }
        app.Clock.Now = app.Clock.Now.AddDays(30);

        await AssertCorrectAsync(app.Client, id, false, 0, HttpStatusCode.OK);

        Assert.Equal(Day, (await RowAsync()).AttendanceDate);
        var history = Assert.Single(await HistoryAsync());
        Assert.Equal(unlinked ? null : app.HostelId, history.HostelIdAtCorrection);
        Assert.Equal(unlinked ? null : "Pacific/Auckland", history.TimeZoneAtCorrection);
    }

    [Fact]
    public async Task History_cannot_be_updated_or_deleted()
    {
        await using var app = await StartAsync();
        await AssertCorrectAsync(app.Client, (await RowAsync()).AttendanceId, false, 0, HttpStatusCode.OK);

        foreach (var sql in new[]
        {
            "UPDATE \"AttendanceCorrections\" SET \"Reason\" = 'rewritten'",
            "DELETE FROM \"AttendanceCorrections\""
        })
        {
            var refused = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(fixture.ConnectionString, sql));
            Assert.Contains("append-only", refused.MessageText);
        }

        Assert.Equal("Marked wrongly", Assert.Single(await HistoryAsync()).Reason);
    }

    [Fact]
    public async Task Migration_keeps_rows_grants_owner_roles_and_never_discards_history()
    {
        const string previous = "20261217155912_AddAttendanceDailyUniqueness";
        var databaseName = $"attendance_correction_{Guid.NewGuid():N}";
        await ExecuteAsync(fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = databaseName, Pooling = false
        }.ConnectionString;
        const string granted = """
            SELECT count(*) FROM "RolePermissionGrants" AS g JOIN system_roles AS r ON r."RoleId" = g."RoleId"
            WHERE g."PermissionCode" LIKE 'attendance.correct%' AND r."RoleCode"
            """;
        try
        {
            await using var context = new HostelDbContext(
                new DbContextOptionsBuilder<HostelDbContext>().UseNpgsql(connectionString).Options);
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync(previous);
            await ExecuteAsync(connectionString, """
                INSERT INTO system_roles ("TenantId", "RoleCode", "RoleName", "Permissions", "IsSystemRole", "CreatedAt")
                VALUES (NULL, 'ADMIN', 'a', '', TRUE, now()), (NULL, 'SUPER_ADMIN', 's', '', TRUE, now()),
                       (NULL, 'WARDEN', 'w', '', TRUE, now());
                INSERT INTO "Attendances"
                    ("TenantId", "StudentId", "AttendanceDate", "IsPresent", "Remarks", "CreatedAt")
                VALUES (1, 1, '2026-06-10T00:00:00Z', TRUE, 'kept', now());
                """);

            await migrator.MigrateAsync();

            Assert.Equal(1L, await CountAsync(connectionString,
                "SELECT count(*) FROM \"Attendances\" WHERE \"Version\" = 0 AND \"Remarks\" = 'kept'"));
            Assert.Equal(4L, await CountAsync(connectionString, granted + " IN ('ADMIN','SUPER_ADMIN')"));
            Assert.Equal(0L, await CountAsync(connectionString, granted + " = 'WARDEN'"));

            // With no history the change can be undone and reapplied.
            await migrator.MigrateAsync(previous);
            Assert.Equal(1L, await CountAsync(connectionString, "SELECT count(*) FROM \"Attendances\""));
            await migrator.MigrateAsync();

            await ExecuteAsync(connectionString, """
                INSERT INTO "AttendanceCorrections"
                    ("TenantId", "AttendanceId", "Version", "OldIsPresent", "NewIsPresent", "OldRemarks",
                     "NewRemarks", "Reason", "CorrectedByUserId", "CorrectedAtUtc")
                SELECT "TenantId", "AttendanceId", 1, TRUE, FALSE, 'kept', 'kept', 'test', 1, now() FROM "Attendances"
                """);
            var refused = await Assert.ThrowsAsync<PostgresException>(() => migrator.MigrateAsync(previous));
            Assert.Contains("destroy history", refused.MessageText);
            Assert.Equal(1L, await CountAsync(connectionString, "SELECT count(*) FROM \"AttendanceCorrections\""));
        }
        finally
        {
            await ExecuteAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    private static readonly string[] Codes =
        [PermissionCodes.CorrectAttendance, PermissionCodes.ViewAttendanceCorrections];

    /// <summary>Moves warden-a to a new role, optionally holding both permissions.</summary>
    private async Task<User> ReassignWardenAsync(string roleCode, long? tenantId, bool isSystem, bool grant)
    {
        await using var context = fixture.CreateDbContext();
        var role = new SystemRole
        {
            TenantId = tenantId, RoleCode = roleCode, RoleName = roleCode,
            IsSystemRole = isSystem, CreatedAt = DateTime.UtcNow
        };
        context.SystemRoles.Add(role);
        await context.SaveChangesAsync();
        if (grant)
        {
            context.RolePermissionGrants.AddRange(Codes.Select(code => new RolePermissionGrant
            {
                TenantId = tenantId, RoleId = role.RoleId, PermissionCode = code
            }));
        }
        var staff = await context.Users.IgnoreQueryFilters()
            .SingleAsync(item => item.UserId == fixture.Data.Users["warden-a"].UserId);
        staff.RoleId = role.RoleId;
        await context.SaveChangesAsync();
        staff.Role = role;
        return staff;
    }

    private static async Task<List<string>> ListedAsync(HttpClient client, string url)
    {
        using var json = JsonDocument.Parse(await client.GetStringAsync(url));
        return json.RootElement.EnumerateArray().Select(item => item.GetProperty("code").GetString()!).ToList();
    }

    private static string Url(long id) => $"/api/Attendance/{id}/corrections";

    private static async Task AssertCorrectAsync(
        HttpClient client, long id, bool present, int version, HttpStatusCode expected)
    {
        using var response = await client.PostAsJsonAsync(Url(id),
            new { IsPresent = present, Reason = "Marked wrongly", ExpectedVersion = version });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{(int)response.StatusCode} {body}");
    }

    private async Task AssertUntouchedAsync()
    {
        var row = await RowAsync();
        Assert.True(row.IsPresent);
        Assert.Equal("first", row.Remarks);
        Assert.Equal(0, row.Version);
        Assert.Empty(await HistoryAsync());
        Assert.Empty(await AuditsAsync());
    }

    private static async Task<int> PresentTodayAsync(HttpClient client, string url)
    {
        using var json = JsonDocument.Parse(await client.GetStringAsync(url));
        var root = json.RootElement;
        return (root.TryGetProperty("data", out var data) ? data : root).GetProperty("presentToday").GetInt32();
    }

    private async Task<Attendance> RowAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.Attendances.IgnoreQueryFilters()
            .SingleAsync(item => item.StudentId == fixture.Data.StudentA.StudentId);
    }

    private async Task<List<AttendanceCorrection>> HistoryAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.AttendanceCorrections.IgnoreQueryFilters().OrderBy(item => item.Version).ToListAsync();
    }

    private async Task<List<AuditLog>> AuditsAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.AuditLogs.IgnoreQueryFilters()
            .Where(item => item.ModuleName == "Attendance" && item.ActionName == "Correct").ToListAsync();
    }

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

    /// <summary>A student marked present, with "first" remarks, in an active India hostel.</summary>
    private async Task<App> StartAsync(string instant = Marked, bool grant = true)
    {
        await fixture.ResetAndSeedAsync();
        var hostelId = await fixture.LinkBranchToHostelAsync(
            fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        await using (var context = fixture.CreateDbContext())
        {
            // The test reset removes what the migration inserted, so restore it.
            context.PermissionDefinitions.AddRange(Codes.Select(code => new PermissionDefinition
            {
                Code = code, Description = code, CreatedAt = DateTime.UtcNow
            }));
            await context.SaveChangesAsync();
            if (grant)
            {
                var owners = await context.SystemRoles
                    .Where(role => role.RoleCode == "ADMIN" || role.RoleCode == "SUPER_ADMIN").ToListAsync();
                context.RolePermissionGrants.AddRange(owners.SelectMany(role =>
                    Codes.Select(code => new RolePermissionGrant { RoleId = role.RoleId, PermissionCode = code })));
                await context.SaveChangesAsync();
            }
        }

        var clock = new MutableClock { Now = DateTimeOffset.Parse(instant) };
        var factory = new ApiFactory(fixture.ConnectionString);
        var configured = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(clock);
        }));
        var app = new App(factory, configured, clock, hostelId);
        app.Client = await app.ClientAsync(fixture, "superadmin-a");
        using var mark = await app.Client.PostAsJsonAsync("/api/Attendance/mark",
            new { fixture.Data.StudentA.StudentId, IsPresent = true, Remarks = "first" });
        Assert.Equal(HttpStatusCode.OK, mark.StatusCode);
        return app;
    }

    private sealed class App(
        ApiFactory factory, WebApplicationFactory<Program> configured, MutableClock clock, long hostelId)
        : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Configured => configured;
        public MutableClock Clock => clock;
        public long HostelId => hostelId;
        public HttpClient Client { get; set; } = null!;

        public Task<HttpClient> ClientAsync(PostgresFixture fixture, string username) =>
            ClientForAsync(fixture.Data.Users[username]);

        public async Task<HttpClient> ClientForAsync(User user)
        {
            var token = await TestJwtTokenFactory.CreateAccessTokenAsync(factory.Services, user);
            var client = configured.CreateClient();
            client.DefaultRequestHeaders.Authorization = new("Bearer", token);
            return client;
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await configured.DisposeAsync();
            factory.Dispose();
        }
    }

    private sealed class MutableClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class FailingAudit : IAuditLogService
    {
        public Task LogAsync(string moduleName, string actionName, string entityName, long entityId,
            string description) => throw new InvalidOperationException("audit unavailable");

        public Task LogForUserAsync(long userId, long tenantId, string moduleName, string actionName,
            string entityName, long entityId, string description) =>
            throw new InvalidOperationException("audit unavailable");

        public Task<List<AuditLog>> GetRecentAsync() => Task.FromResult(new List<AuditLog>());
    }
}
