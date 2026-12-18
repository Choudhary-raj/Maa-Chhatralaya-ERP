using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Every new attendance record keeps the branch the student belonged to when it was marked. The value
/// is never changed by a transfer or a correction, and records that predate it stay null (never
/// inferred or backfilled).
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class AttendanceBranchIdentityTests(PostgresFixture fixture)
{
    private const string Migration = "AddAttendanceBranchIdentity";
    private const string ForeignKey = "FK_Attendances_branches_TenantId_BranchId";

    [Fact]
    public async Task A_new_record_keeps_the_students_validated_branch()
    {
        var (factory, client) = await StartAsync();
        using var _ = factory;
        using var __ = client;
        var student = fixture.Data.StudentA;

        Assert.Equal(HttpStatusCode.OK, (await MarkAsync(client, student.StudentId)).StatusCode);

        var record = Assert.Single(await RecordsAsync(student.StudentId));
        Assert.Equal(student.BranchId, record.BranchId);
        Assert.Equal(student.TenantId, record.TenantId);
    }

    [Theory]
    [InlineData("branch-inactive")]
    [InlineData("branch-without-hostel")]
    [InlineData("hostel-inactive")]
    public async Task An_inactive_or_unlinked_branch_is_rejected_without_a_record_or_audit(string state)
    {
        var (factory, client) = await StartAsync();
        using var _ = factory;
        using var __ = client;
        var student = fixture.Data.StudentA;
        await using (var context = fixture.CreateDbContext())
        {
            switch (state)
            {
                case "branch-inactive":
                    await context.Branches.IgnoreQueryFilters().Where(item => item.BranchId == student.BranchId)
                        .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
                    break;
                case "branch-without-hostel":
                    await context.Branches.IgnoreQueryFilters().Where(item => item.BranchId == student.BranchId)
                        .ExecuteUpdateAsync(set => set.SetProperty(item => item.HostelId, (long?)null));
                    break;
                default:
                    await context.Hostels.IgnoreQueryFilters().Where(item => item.TenantId == student.TenantId)
                        .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
                    break;
            }
        }

        var response = await MarkAsync(client, student.StudentId);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(await RecordsAsync(student.StudentId));
        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.AuditLogs.AnyAsync(item => item.ModuleName == "Attendance"));
    }

    [Fact]
    public async Task A_transfer_never_changes_the_branch_of_earlier_records()
    {
        var (factory, client) = await StartAsync();
        using var _ = factory;
        using var __ = client;
        var student = fixture.Data.StudentA;
        await MarkAsync(client, student.StudentId);
        var before = Assert.Single(await RecordsAsync(student.StudentId));
        var destinationBed = await AddTransferTargetAsync(student);

        var transfer = await client.PostAsJsonAsync(
            $"/api/students/{student.StudentId}/transfer", new { destinationBedId = destinationBed.BedId });

        Assert.Equal(HttpStatusCode.OK, transfer.StatusCode);
        await using var verify = fixture.CreateDbContext();
        Assert.NotEqual(student.BranchId, (await verify.Students.SingleAsync(item => item.StudentId == student.StudentId)).BranchId);
        var after = Assert.Single(await RecordsAsync(student.StudentId));
        Assert.Equal(student.BranchId, after.BranchId);
        Assert.Equal(before.AttendanceId, after.AttendanceId);
        Assert.Equal(before.Version, after.Version);
    }

    [Fact]
    public async Task A_correction_keeps_the_branch_and_legacy_records_stay_null()
    {
        var (factory, client) = await StartAsync();
        using var _ = factory;
        using var __ = client;
        var student = fixture.Data.StudentA;
        await MarkAsync(client, student.StudentId);
        var marked = Assert.Single(await RecordsAsync(student.StudentId));
        var legacy = await AddLegacyRecordAsync(student, daysAgo: 3);

        var corrected = await client.PostAsJsonAsync($"/api/Attendance/{marked.AttendanceId}/corrections",
            new { IsPresent = !marked.IsPresent, Reason = "Marked wrongly", ExpectedVersion = 0 });
        var legacyCorrected = await client.PostAsJsonAsync($"/api/Attendance/{legacy.AttendanceId}/corrections",
            new { IsPresent = !legacy.IsPresent, Reason = "Marked wrongly", ExpectedVersion = 0 });

        Assert.Equal(HttpStatusCode.OK, corrected.StatusCode);
        Assert.Equal(HttpStatusCode.OK, legacyCorrected.StatusCode);
        var records = (await RecordsAsync(student.StudentId)).ToDictionary(item => item.AttendanceId);
        Assert.Equal(student.BranchId, records[marked.AttendanceId].BranchId);
        Assert.Equal(1, records[marked.AttendanceId].Version);
        Assert.Null(records[legacy.AttendanceId].BranchId);
        Assert.Equal(1, records[legacy.AttendanceId].Version);
    }

    [Fact]
    public async Task Another_tenants_student_is_rejected_and_the_database_refuses_a_foreign_branch()
    {
        var (factory, client) = await StartAsync();
        using var _ = factory;
        using var __ = client;
        var own = fixture.Data.StudentA;
        var foreign = fixture.Data.StudentB;

        Assert.Equal(HttpStatusCode.NotFound, (await MarkAsync(client, foreign.StudentId)).StatusCode);
        Assert.Empty(await RecordsAsync(foreign.StudentId));

        // Tenant A's record cannot point at tenant B's branch, even by direct write.
        var refused = await Assert.ThrowsAsync<DbUpdateException>(() => InsertAsync(own.TenantId, own.StudentId, foreign.BranchId));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<PostgresException>(refused.InnerException).SqlState);
        await InsertAsync(own.TenantId, own.StudentId, own.BranchId, daysAgo: 5);
        await InsertAsync(own.TenantId, own.StudentId, null, daysAgo: 6);
    }

    [Fact]
    public async Task The_migration_only_adds_a_nullable_column_and_leaves_legacy_rows_untouched()
    {
        var databaseName = $"attendance_branch_{Guid.NewGuid():N}";
        await ExecuteAsync(fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = databaseName, Pooling = false
        }.ConnectionString;
        const string rows = """SELECT concat_ws('|', "AttendanceId", "TenantId", "StudentId", "AttendanceDate", "IsPresent", "Remarks", "CreatedAt", "Version") FROM "Attendances" ORDER BY 1""";
        try
        {
            await using var context = new HostelDbContext(
                new DbContextOptionsBuilder<HostelDbContext>().UseNpgsql(connectionString).Options);
            var migrator = context.GetService<IMigrator>();
            var migrations = context.Database.GetMigrations().ToList();
            var current = Assert.Single(migrations, id => id.EndsWith("_" + Migration, StringComparison.Ordinal));
            var previous = migrations[migrations.IndexOf(current) - 1];
            await migrator.MigrateAsync(previous);
            await ExecuteAsync(connectionString, """
                INSERT INTO "Attendances" ("TenantId", "StudentId", "AttendanceDate", "IsPresent", "Remarks", "CreatedAt", "Version")
                VALUES (1, 11, '2026-06-01', TRUE, 'a', now(), 0), (1, 12, '2026-06-01', FALSE, 'b', now(), 2),
                       (2, 21, '2026-06-02', TRUE, '', now(), 0);
                """);
            var before = await QueryAsync(connectionString, rows);

            await migrator.MigrateAsync(current);

            Assert.Equal(before, await QueryAsync(connectionString, rows));
            Assert.Equal(["YES"], await QueryAsync(connectionString,
                """SELECT is_nullable FROM information_schema.columns WHERE table_name = 'Attendances' AND column_name = 'BranchId'"""));
            Assert.Equal(["3"], await QueryAsync(connectionString,
                """SELECT count(*)::text FROM "Attendances" WHERE "BranchId" IS NULL"""));
            Assert.Equal([ForeignKey], await QueryAsync(connectionString,
                $"SELECT conname FROM pg_constraint WHERE conname = '{ForeignKey}'"));

            // Rolling back drops only the new column, index and key.
            await migrator.MigrateAsync(previous);
            Assert.Equal(before, await QueryAsync(connectionString, rows));
            Assert.Empty(await QueryAsync(connectionString,
                """SELECT column_name FROM information_schema.columns WHERE table_name = 'Attendances' AND column_name = 'BranchId'"""));
        }
        finally
        {
            await ExecuteAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    private async Task<(ApiFactory Factory, HttpClient Client)> StartAsync()
    {
        await fixture.ResetAndSeedAsync();
        // The seed marks every student today; start from a clean slate.
        await fixture.ClearAttendanceAsync(fixture.Data.StudentA.StudentId);
        await fixture.ClearAttendanceAsync(fixture.Data.StudentB.StudentId);
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
        var factory = new ApiFactory(fixture.ConnectionString);
        return (factory, await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]));
    }

    private static Task<HttpResponseMessage> MarkAsync(HttpClient client, long studentId) =>
        client.PostAsJsonAsync("/api/Attendance/mark", new { StudentId = studentId, IsPresent = true, Remarks = "branch" });

    private async Task<List<Attendance>> RecordsAsync(long studentId)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Attendances.IgnoreQueryFilters().AsNoTracking()
            .Where(item => item.StudentId == studentId).OrderBy(item => item.AttendanceId).ToListAsync();
    }

    private async Task<Attendance> AddLegacyRecordAsync(Student student, int daysAgo) =>
        await InsertAsync(student.TenantId, student.StudentId, null, daysAgo);

    private async Task<Attendance> InsertAsync(long tenantId, long studentId, long? branchId, int daysAgo = 1)
    {
        await using var context = fixture.CreateDbContext();
        var record = new Attendance
        {
            TenantId = tenantId, StudentId = studentId, BranchId = branchId, IsPresent = true,
            AttendanceDate = DateTime.UtcNow.Date.AddDays(-daysAgo), CreatedAt = DateTime.UtcNow.AddDays(-daysAgo)
        };
        context.Attendances.Add(record);
        await context.SaveChangesAsync();
        return record;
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
            TenantId = student.TenantId, BranchCode = "ATTX", BranchName = "Attendance transfer branch",
            IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        var room = new Room
        {
            TenantId = student.TenantId, BranchId = branch.BranchId, RoomNumber = "ATTX-1",
            Capacity = 2, IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Rooms.Add(room);
        await context.SaveChangesAsync();
        var bed = new Bed
        {
            TenantId = student.TenantId, RoomId = room.RoomId, BedNumber = "ATTX-B1", IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Beds.Add(bed);
        await context.SaveChangesAsync();
        return bed;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<List<string>> QueryAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var result = new List<string>();
        while (await reader.ReadAsync())
        {
            result.Add(reader.GetString(0));
        }
        return result;
    }
}
