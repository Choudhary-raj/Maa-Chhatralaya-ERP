using System.Globalization;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class AssignedAmountCheckMigrationTests
{
    private const string PreviousMigration = "20261216103129_AddStructurePermissions";
    private const string Migration = "20261217055901_AddAssignedAmountCheckConstraint";
    private const string Constraint = "CK_StudentFeeAssignments_AssignedAmount";

    private readonly PostgresFixture _fixture;

    public AssignedAmountCheckMigrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Migration_preserves_rows_enforces_non_negative_amounts_and_rolls_back() =>
        await WithPreviousSchemaAsync(async (context, connectionString) =>
        {
            var migrator = context.GetService<IMigrator>();
            await InsertAsync(connectionString, 0m);
            await InsertAsync(connectionString, 100m);
            var before = await RowsAsync(connectionString);

            await migrator.MigrateAsync(Migration);

            Assert.Equal(before, await RowsAsync(connectionString));
            Assert.True(await ConstraintExistsAsync(connectionString, Constraint));

            await AssertRejectedAsync(() => InsertAsync(connectionString, -1m));
            await AssertRejectedAsync(() => InsertAsync(connectionString, -0.01m));
            await AssertRejectedAsync(() => ExecuteAsync(
                connectionString, "UPDATE \"StudentFeeAssignments\" SET \"AssignedAmount\" = -1"));
            Assert.Equal(before, await RowsAsync(connectionString));

            await InsertAsync(connectionString, 0m);
            await InsertAsync(connectionString, 0.01m);
            await InsertAsync(connectionString, 100m);
            var accepted = await RowsAsync(connectionString);
            Assert.Equal(5, accepted.Count);

            await migrator.MigrateAsync(PreviousMigration);

            Assert.False(await ConstraintExistsAsync(connectionString, Constraint));
            Assert.True(await ConstraintExistsAsync(
                connectionString, "CK_StudentFeeAssignments_PayableStatus"));
            Assert.Equal(accepted, await RowsAsync(connectionString));
            Assert.DoesNotContain(Migration, await context.Database.GetAppliedMigrationsAsync());

            await migrator.MigrateAsync(Migration);

            Assert.True(await ConstraintExistsAsync(connectionString, Constraint));
            Assert.Equal(accepted, await RowsAsync(connectionString));
        });

    [Fact]
    public async Task Migration_fails_and_leaves_data_unchanged_when_a_negative_row_exists() =>
        await WithPreviousSchemaAsync(async (context, connectionString) =>
        {
            await InsertAsync(connectionString, -1m);
            var before = await RowsAsync(connectionString);

            await AssertRejectedAsync(() => context.GetService<IMigrator>().MigrateAsync(Migration));

            Assert.Equal(before, await RowsAsync(connectionString));
            Assert.False(await ConstraintExistsAsync(connectionString, Constraint));
            Assert.DoesNotContain(Migration, await context.Database.GetAppliedMigrationsAsync());
        });

    private async Task WithPreviousSchemaAsync(Func<HostelDbContext, string, Task> test)
    {
        var databaseName = $"assigned_amount_check_{Guid.NewGuid():N}";
        await ExecuteAsync(_fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(_fixture.ConnectionString)
        {
            Database = databaseName,
            Pooling = false
        }.ConnectionString;

        try
        {
            await using var context = new HostelDbContext(
                new DbContextOptionsBuilder<HostelDbContext>().UseNpgsql(connectionString).Options);
            await context.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            await test(context, connectionString);
        }
        finally
        {
            await ExecuteAsync(
                _fixture.ConnectionString, $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    private static async Task AssertRejectedAsync(Func<Task> action)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(action);
        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
        Assert.Equal(Constraint, exception.ConstraintName);
    }

    private static Task InsertAsync(string connectionString, decimal amount) =>
        ExecuteAsync(
            connectionString,
            $"""
            INSERT INTO "StudentFeeAssignments"
                ("TenantId", "StudentId", "FeeStructureId", "AssignedAmount",
                 "EffectiveFrom", "IsActive", "DueDate", "CreatedByUserId")
            VALUES (1, 1, 1, {amount.ToString(CultureInfo.InvariantCulture)}, now(), TRUE, now(), 1)
            """);

    private static async Task<List<string>> RowsAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT t::text FROM \"StudentFeeAssignments\" t ORDER BY t.\"Id\"", connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            rows.Add(reader.GetString(0));
        }

        return rows;
    }

    private static async Task<bool> ConstraintExistsAsync(string connectionString, string name)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = @name)", connection);
        command.Parameters.AddWithValue("name", name);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
