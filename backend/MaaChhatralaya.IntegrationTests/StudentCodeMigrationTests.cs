using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

public sealed class StudentCodeMigrationTests
{
    [Fact]
    public async Task Backfill_requires_series_and_assigns_ordered_codes_without_changing_ids()
    {
        await using var container = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("student_code_migration_test")
            .WithUsername("postgres")
            .WithPassword("integration-test-password")
            .Build();
        await container.StartAsync();
        var options = new DbContextOptionsBuilder<HostelDbContext>()
            .UseNpgsql(container.GetConnectionString())
            .Options;

        await using var context = new HostelDbContext(options);
        await context.Database.ExecuteSqlRawAsync(
            "CREATE ROLE maa_chhatralaya_app NOLOGIN; CREATE EXTENSION IF NOT EXISTS btree_gist;");
        await context.Database.MigrateAsync("20261212163412_AddNumberSeries");
        await context.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO tenants ("TenantId", "TenantCode", "OrganizationName", "BusinessMode",
                                 "FlatModeEnabled", "IsActive", "CreatedAt", "UpdatedAt")
            VALUES (101, 'A', 'A', 'Hostel', false, true, now(), now()),
                   (102, 'B', 'B', 'Hostel', false, true, now(), now());
            INSERT INTO "Students" ("StudentId", "TenantId", "BranchId", "RoomId", "BedId",
                                    "FullName", "MobileNumber", "Email", "Address", "IsActive", "CreatedAt")
            VALUES (30, 101, 1, 1, 1, 'A30', '', '', '', true, now()),
                   (10, 101, 1, 1, 1, 'A10', '', '', '', true, now()),
                   (20, 102, 1, 1, 1, 'B20', '', '', '', true, now());
            INSERT INTO number_series ("TenantId", "IdentifierType", "Prefix", "LastNumber")
            VALUES (101, 1, 'MCH-2026', 9);
            """);

        var missing = await Assert.ThrowsAsync<PostgresException>(() => context.Database.MigrateAsync());
        Assert.Contains("Student number series missing", missing.MessageText);
        await using (var connection = new NpgsqlConnection(container.GetConnectionString()))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                """
                SELECT (SELECT count(*) FROM information_schema.columns
                        WHERE table_schema = 'public' AND table_name = 'Students'
                          AND column_name = 'StudentCode'),
                       (SELECT "LastNumber" FROM number_series WHERE "TenantId" = 101)
                """, connection);
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(0L, reader.GetInt64(0));
            Assert.Equal(9L, reader.GetInt64(1));
        }

        await context.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO number_series ("TenantId", "IdentifierType", "Prefix", "LastNumber")
            VALUES (102, 1, 'B', 9223372036854775807);
            """);
        var exhausted = await Assert.ThrowsAsync<PostgresException>(() => context.Database.MigrateAsync());
        Assert.Contains("Student number series exhausted", exhausted.MessageText);
        await context.Database.ExecuteSqlRawAsync(
            """UPDATE number_series SET "LastNumber" = 999999 WHERE "TenantId" = 102;""");
        await context.Database.MigrateAsync("20261212170341_AddStudentCode");
        await using (var connection = new NpgsqlConnection(container.GetConnectionString()))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                """
                SELECT "StudentCode" FROM "Students" WHERE "StudentId" = 30;
                SELECT "Prefix", "LastNumber" FROM number_series WHERE "TenantId" = 101;
                """, connection);
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal("MCH-2026-STU-000011", reader.GetString(0));
            Assert.True(await reader.NextResultAsync());
            Assert.True(await reader.ReadAsync());
            Assert.Equal("MCH-2026", reader.GetString(0));
            Assert.Equal(11, reader.GetInt64(1));
        }

        await context.Database.MigrateAsync();

        await using (var connection = new NpgsqlConnection(container.GetConnectionString()))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                """
                SELECT "StudentId", "StudentCode" FROM "Students" ORDER BY "StudentId";
                SELECT "TenantId", "LastNumber", "ConfigurationVersion", "Prefix"
                FROM number_series ORDER BY "TenantId";
                """, connection);
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(10, reader.GetInt64(0));
            Assert.Equal("MCH-2026-STU-000010", reader.GetString(1));
            Assert.True(await reader.ReadAsync());
            Assert.Equal(20, reader.GetInt64(0));
            Assert.Equal("B-STU-1000000", reader.GetString(1));
            Assert.True(await reader.ReadAsync());
            Assert.Equal(30, reader.GetInt64(0));
            Assert.Equal("MCH-2026-STU-000011", reader.GetString(1));
            Assert.False(await reader.ReadAsync());
            Assert.True(await reader.NextResultAsync());
            Assert.True(await reader.ReadAsync());
            Assert.Equal(101, reader.GetInt64(0));
            Assert.Equal(11, reader.GetInt64(1));
            Assert.Equal(1, reader.GetInt64(2));
            Assert.Equal("MCH-2026", reader.GetString(3));
            Assert.True(await reader.ReadAsync());
            Assert.Equal(102, reader.GetInt64(0));
            Assert.Equal(1000000, reader.GetInt64(1));
            Assert.Equal(1, reader.GetInt64(2));
        }

        var duplicate = await Assert.ThrowsAsync<PostgresException>(() =>
            context.Database.ExecuteSqlRawAsync(
                """
                UPDATE "Students" SET "StudentCode" = 'MCH-2026-STU-000010'
                WHERE "StudentId" = 30;
                """));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, duplicate.SqlState);
        var missingCode = await Assert.ThrowsAsync<PostgresException>(() =>
            context.Database.ExecuteSqlRawAsync(
                """UPDATE "Students" SET "StudentCode" = NULL WHERE "StudentId" = 30;"""));
        Assert.Equal(PostgresErrorCodes.NotNullViolation, missingCode.SqlState);
    }
}
