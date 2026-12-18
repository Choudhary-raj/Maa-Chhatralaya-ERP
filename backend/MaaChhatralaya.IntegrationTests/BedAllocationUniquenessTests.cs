using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Configurations;
using MaaChhatralaya.Persistence.Contexts;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// The database itself allows at most one active allocation per bed and per student, while released
/// allocations stay unconstrained history. The service checks and row locks remain the first line of
/// defence; these tests cover the backstop.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class BedAllocationUniquenessTests(PostgresFixture fixture)
{
    private const string Migration = "AddActiveBedAllocationUniqueness";
    private const string BedIndex = BedAllocationConfiguration.ActiveBedIndex;
    private const string StudentIndex = BedAllocationConfiguration.ActiveStudentIndex;

    [Fact]
    public async Task Both_partial_unique_indexes_exist_and_cover_only_active_rows()
    {
        await fixture.ResetAndSeedAsync();

        var definitions = await QueryAsync(fixture.ConnectionString,
            """SELECT indexname || ' :: ' || indexdef FROM pg_indexes WHERE tablename = 'BedAllocations' AND indexname LIKE 'UX\_%' ORDER BY 1""");

        Assert.Equal(2, definitions.Count);
        Assert.Contains(definitions, item => item.StartsWith(BedIndex) && item.Contains("UNIQUE") &&
            item.Contains("(\"BedId\")") && item.Contains("\"IsActive\" = true"));
        Assert.Contains(definitions, item => item.StartsWith(StudentIndex) && item.Contains("UNIQUE") &&
            item.Contains("(\"StudentId\")") && item.Contains("\"IsActive\" = true"));
    }

    [Theory]
    [InlineData("bed", BedIndex)]
    [InlineData("student", StudentIndex)]
    public async Task A_second_active_allocation_for_the_same_bed_or_student_is_rejected(string kind, string index)
    {
        await fixture.ResetAndSeedAsync();
        await InsertAsync(student: 101, bed: 201, active: true);

        var refused = await Assert.ThrowsAsync<DbUpdateException>(() => InsertAsync(
            student: kind == "student" ? 101 : 102,
            bed: kind == "bed" ? 201 : 202,
            active: true));

        var violation = Assert.IsType<PostgresException>(refused.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, violation.SqlState);
        Assert.Equal(index, violation.ConstraintName);
        Assert.Equal(1L, await CountAsync("""SELECT count(*) FROM "BedAllocations" """));
    }

    [Fact]
    public async Task Released_history_is_unconstrained_and_a_bed_or_student_can_be_reallocated()
    {
        await fixture.ResetAndSeedAsync();
        for (var round = 0; round < 3; round++)
        {
            await InsertAsync(student: 101, bed: 201, active: false);
            await InsertAsync(student: 102, bed: 201, active: false);
            await InsertAsync(student: 101, bed: 202, active: false);
        }

        await InsertAsync(student: 101, bed: 201, active: true);
        await ReleaseAllAsync(bed: 201);
        await InsertAsync(student: 102, bed: 201, active: true);
        await InsertAsync(student: 101, bed: 202, active: true);

        Assert.Equal(12L, await CountAsync("""SELECT count(*) FROM "BedAllocations" """));
        Assert.Equal(2L, await CountAsync("""SELECT count(*) FROM "BedAllocations" WHERE "IsActive" """));
    }

    [Fact]
    public async Task Parallel_inserts_for_one_bed_or_one_student_admit_exactly_one()
    {
        await fixture.ResetAndSeedAsync();

        var sameBed = await Task.WhenAll(Enumerable.Range(1, 8)
            .Select(index => TryInsertAsync(student: 300 + index, bed: 400, active: true)));
        var sameStudent = await Task.WhenAll(Enumerable.Range(1, 8)
            .Select(index => TryInsertAsync(student: 500, bed: 600 + index, active: true)));

        Assert.Single(sameBed, succeeded => succeeded);
        Assert.Single(sameStudent, succeeded => succeeded);
        Assert.Equal(1L, await CountAsync("""SELECT count(*) FROM "BedAllocations" WHERE "BedId" = 400 """));
        Assert.Equal(1L, await CountAsync("""SELECT count(*) FROM "BedAllocations" WHERE "StudentId" = 500 """));
    }

    [Theory]
    [InlineData("bed", "Bed is already occupied.")]
    [InlineData("student", "Student already has an active bed.")]
    public async Task A_violation_that_reaches_the_database_is_reported_as_a_business_conflict(string kind, string message)
    {
        await fixture.ResetAndSeedAsync();
        await InsertAsync(student: 101, bed: 201, active: true);

        foreach (var viaBedRepository in new[] { false, true })
        {
            await using var context = fixture.CreateDbContext();
            var allocations = new BedAllocationRepository(context);
            await allocations.AddAsync(New(
                student: kind == "student" ? 101 : 102,
                bed: kind == "bed" ? 201 : 202,
                active: true));

            var conflict = await Assert.ThrowsAsync<BusinessRuleException>(() => viaBedRepository
                ? new BedRepository(context).SaveChangesAsync()
                : allocations.SaveChangesAsync());

            Assert.Equal(message, conflict.Message);
        }
        Assert.Equal(1L, await CountAsync("""SELECT count(*) FROM "BedAllocations" """));
    }

    [Fact]
    public async Task The_migration_only_adds_the_indexes_and_preserves_every_allocation()
    {
        var databaseName = $"bed_allocation_unique_{Guid.NewGuid():N}";
        await ExecuteAsync(fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = databaseName, Pooling = false
        }.ConnectionString;
        const string all = """SELECT t::text FROM "BedAllocations" t ORDER BY t."AllocationId" """;
        const string indexes = """SELECT indexname FROM pg_indexes WHERE tablename = 'BedAllocations' AND indexname LIKE 'UX\_%' ORDER BY 1""";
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
                INSERT INTO "BedAllocations" ("TenantId", "StudentId", "BedId", "AllocatedDate", "ReleasedDate", "IsActive", "CreatedAt")
                VALUES (1, 11, 21, now(), now(), FALSE, now()), (1, 12, 21, now(), now(), FALSE, now()),
                       (1, 11, 22, now(), now(), FALSE, now()), (1, 11, 21, now(), NULL, TRUE, now()),
                       (1, 12, 23, now(), NULL, TRUE, now());
                """);
            var before = await QueryAsync(connectionString, all);
            Assert.Empty(await QueryAsync(connectionString, indexes));

            await migrator.MigrateAsync(current);

            Assert.Equal(before, await QueryAsync(connectionString, all));
            Assert.Equal([BedIndex, StudentIndex], await QueryAsync(connectionString, indexes));

            // Rolling back removes only the indexes; no allocation changes.
            await migrator.MigrateAsync(previous);
            Assert.Equal(before, await QueryAsync(connectionString, all));
            Assert.Empty(await QueryAsync(connectionString, indexes));
        }
        finally
        {
            await ExecuteAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    [Fact]
    public async Task The_migration_refuses_existing_duplicates_without_changing_any_data()
    {
        var databaseName = $"bed_allocation_dups_{Guid.NewGuid():N}";
        await ExecuteAsync(fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = databaseName, Pooling = false
        }.ConnectionString;
        const string all = """SELECT t::text FROM "BedAllocations" t ORDER BY t."AllocationId" """;
        try
        {
            await using var context = new HostelDbContext(
                new DbContextOptionsBuilder<HostelDbContext>().UseNpgsql(connectionString).Options);
            var migrator = context.GetService<IMigrator>();
            var migrations = context.Database.GetMigrations().ToList();
            var current = Assert.Single(migrations, id => id.EndsWith("_" + Migration, StringComparison.Ordinal));
            await migrator.MigrateAsync(migrations[migrations.IndexOf(current) - 1]);
            await ExecuteAsync(connectionString, """
                INSERT INTO "BedAllocations" ("TenantId", "StudentId", "BedId", "AllocatedDate", "IsActive", "CreatedAt")
                VALUES (1, 11, 21, now(), TRUE, now()), (1, 12, 21, now(), TRUE, now());
                """);
            var before = await QueryAsync(connectionString, all);

            var refused = await Assert.ThrowsAsync<PostgresException>(() => migrator.MigrateAsync(current));

            Assert.Equal(PostgresErrorCodes.UniqueViolation, refused.SqlState);
            Assert.Equal(before, await QueryAsync(connectionString, all));
            Assert.Empty(await QueryAsync(connectionString,
                """SELECT indexname FROM pg_indexes WHERE tablename = 'BedAllocations' AND indexname LIKE 'UX\_%'"""));
        }
        finally
        {
            await ExecuteAsync(fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    private static BedAllocation New(long student, long bed, bool active) => new()
    {
        TenantId = 1, StudentId = student, BedId = bed, IsActive = active,
        AllocatedDate = DateTime.UtcNow, ReleasedDate = active ? null : DateTime.UtcNow
    };

    private async Task InsertAsync(long student, long bed, bool active)
    {
        await using var context = fixture.CreateDbContext();
        context.BedAllocations.Add(New(student, bed, active));
        await context.SaveChangesAsync();
    }

    private async Task<bool> TryInsertAsync(long student, long bed, bool active)
    {
        try
        {
            await InsertAsync(student, bed, active);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    private async Task ReleaseAllAsync(long bed)
    {
        await using var context = fixture.CreateDbContext();
        await context.BedAllocations.IgnoreQueryFilters().Where(item => item.BedId == bed && item.IsActive)
            .ExecuteUpdateAsync(set => set
                .SetProperty(item => item.IsActive, false)
                .SetProperty(item => item.ReleasedDate, DateTime.UtcNow));
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<long> CountAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<List<string>> QueryAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            rows.Add(reader.GetString(0));
        }
        return rows;
    }
}
