using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Hostel to Branch foundation, Phase 1 (migration A): nullable Branch.HostelId with a
/// tenant-scoped composite foreign key to Hostels(TenantId, HostelId), ON DELETE RESTRICT.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class HostelBranchFoundationMigrationTests
{
    private const string PreviousMigration = "20261214161110_AddHostelNameUniqueness";
    private const string MigrationA = "20261214181747_AddHostelBranchFoundation";
    private const string MainBranchMigration = "20261215141408_AddMainBranchIdentity";
    private const string HostelCodeUniquenessMigration = "20261215170026_AddHostelCodeUniqueness";
    private const string HostelCodeLengthMigration = "20261215175111_LimitHostelCodeForMainBranchCode";
    private const string ForeignKeyName = "FK_branches_Hostels_TenantId_HostelId";

    private readonly PostgresFixture _fixture;

    public HostelBranchFoundationMigrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Migration_a_applies_to_existing_branches_and_preserves_them_with_null_hostel()
    {
        var databaseName = $"migration_a_{Guid.NewGuid():N}";
        await ExecuteAsync(_fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(_fixture.ConnectionString)
        {
            Database = databaseName,
            Pooling = false
        }.ConnectionString;

        try
        {
            await using (var context = CreateContext(connectionString))
            {
                await context.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            }

            await ExecuteAsync(
                connectionString,
                """
                INSERT INTO tenants ("TenantId", "TenantCode", "OrganizationName", "BusinessMode",
                    "FlatModeEnabled", "IsActive", "CreatedAt", "UpdatedAt")
                VALUES (901, 'T901', 'Migration A tenant', 'Hostel', FALSE, TRUE, now(), now());
                INSERT INTO branches ("BranchId", "TenantId", "BranchCode", "BranchName", "IsActive", "CreatedAt")
                VALUES (9001, 901, 'MAIN', 'Main Branch', TRUE, now()),
                       (9002, 901, 'OLD', 'Old Branch', FALSE, now());
                """);

            await using (var context = CreateContext(connectionString))
            {
                await context.GetService<IMigrator>().MigrateAsync(MigrationA);
                Assert.Equal(MigrationA, (await context.Database.GetAppliedMigrationsAsync()).Last());
            }

            var rows = await QueryAsync(
                connectionString,
                """
                SELECT "BranchId", "TenantId", "BranchCode", "BranchName", "IsActive", "HostelId" IS NULL
                FROM branches ORDER BY "BranchId"
                """);
            Assert.Equal(
                [
                    "9001|901|MAIN|Main Branch|True|True",
                    "9002|901|OLD|Old Branch|False|True"
                ],
                rows);
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await ExecuteAsync(
                _fixture.ConnectionString,
                $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    [Fact]
    public async Task Existing_branches_have_null_hostel_after_migration()
    {
        await _fixture.ResetAndSeedAsync();
        await using var context = _fixture.CreateDbContext();

        var hostelIds = await context.Branches
            .IgnoreQueryFilters()
            .Select(branch => branch.HostelId)
            .ToListAsync();

        Assert.NotEmpty(hostelIds);
        Assert.All(hostelIds, hostelId => Assert.Null(hostelId));
    }

    [Fact]
    public async Task Same_tenant_hostel_reference_is_accepted()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Linked Hostel");

        await using var context = _fixture.CreateDbContext();
        var branch = NewBranch(tenantId, hostelId, "LINKED");
        context.Branches.Add(branch);
        await context.SaveChangesAsync();

        var stored = await QueryAsync(
            _fixture.ConnectionString,
            $"""SELECT "HostelId" FROM branches WHERE "BranchId" = {branch.BranchId}""");
        Assert.Equal([hostelId.ToString()], stored);
    }

    [Fact]
    public async Task Cross_tenant_hostel_reference_is_rejected_by_the_database()
    {
        await _fixture.ResetAndSeedAsync();
        var foreignHostelId = await AddHostelAsync(
            _fixture.Data.TenantB.TenantId,
            "Foreign Hostel");

        await using var context = _fixture.CreateDbContext();
        context.Branches.Add(
            NewBranch(_fixture.Data.TenantA.TenantId, foreignHostelId, "CROSS"));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
        var postgres = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, postgres.SqlState);
        Assert.Equal(ForeignKeyName, postgres.ConstraintName);
    }

    [Fact]
    public async Task Cross_tenant_hostel_reference_is_rejected_for_direct_sql_writes()
    {
        await _fixture.ResetAndSeedAsync();
        var foreignHostelId = await AddHostelAsync(
            _fixture.Data.TenantB.TenantId,
            "Foreign Hostel Sql");

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => ExecuteAsync(
                _fixture.ConnectionString,
                $"""
                UPDATE branches SET "HostelId" = {foreignHostelId}
                WHERE "TenantId" = {_fixture.Data.TenantA.TenantId}
                """));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, exception.SqlState);
        Assert.Equal(ForeignKeyName, exception.ConstraintName);
    }

    [Fact]
    public async Task Hostel_delete_is_restricted_while_a_branch_references_it()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Parent Hostel");
        await using (var context = _fixture.CreateDbContext())
        {
            context.Branches.Add(NewBranch(tenantId, hostelId, "CHILD"));
            await context.SaveChangesAsync();
        }

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => ExecuteAsync(
                _fixture.ConnectionString,
                $"""DELETE FROM "Hostels" WHERE "HostelId" = {hostelId}"""));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, exception.SqlState);
        Assert.Equal(ForeignKeyName, exception.ConstraintName);

        var remaining = await QueryAsync(
            _fixture.ConnectionString,
            $"""SELECT count(*) FROM "Hostels" WHERE "HostelId" = {hostelId}""");
        Assert.Equal(["1"], remaining);
    }

    [Fact]
    public async Task Schema_matches_the_migration_a_specification()
    {
        var rows = await QueryAsync(
            _fixture.ConnectionString,
            $"""
            SELECT conname, contype, confdeltype, pg_get_constraintdef(oid)
            FROM pg_constraint
            WHERE conname IN ('{ForeignKeyName}', 'AK_Hostels_TenantId_HostelId')
            ORDER BY conname
            """);
        Assert.Equal(
            [
                "AK_Hostels_TenantId_HostelId|u| |UNIQUE (\"TenantId\", \"HostelId\")",
                $"{ForeignKeyName}|f|r|FOREIGN KEY (\"TenantId\", \"HostelId\") REFERENCES \"Hostels\"(\"TenantId\", \"HostelId\") ON DELETE RESTRICT"
            ],
            rows);

        var index = await QueryAsync(
            _fixture.ConnectionString,
            """SELECT indexdef FROM pg_indexes WHERE indexname = 'IX_branches_TenantId_HostelId'""");
        Assert.Equal(
            ["CREATE INDEX \"IX_branches_TenantId_HostelId\" ON public.branches USING btree (\"TenantId\", \"HostelId\")"],
            index);

        var column = await QueryAsync(
            _fixture.ConnectionString,
            """
            SELECT data_type, is_nullable FROM information_schema.columns
            WHERE table_name = 'branches' AND column_name = 'HostelId'
            """);
        Assert.Equal(["bigint|YES"], column);
    }

    [Fact]
    public async Task Model_snapshot_has_no_pending_changes()
    {
        await using var context = _fixture.CreateDbContext();

        Assert.False(context.Database.HasPendingModelChanges());
        Assert.Contains(MigrationA, context.Database.GetMigrations());
        var migrations = context.Database.GetMigrations().ToArray();
        Assert.Contains(MainBranchMigration, migrations);
        Assert.Contains(HostelCodeUniquenessMigration, migrations);
        Assert.Equal(HostelCodeLengthMigration, migrations.Last());
    }

    private async Task<long> AddHostelAsync(long tenantId, string name)
    {
        await using var context = _fixture.CreateDbContext();
        var hostel = new Hostel
        {
            TenantId = tenantId,
            HostelName = name,
            HostelCode = $"H-{Guid.NewGuid():N}",
            Address = "Test address",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Hostels.Add(hostel);
        await context.SaveChangesAsync();
        return hostel.HostelId;
    }

    private static Branch NewBranch(long tenantId, long hostelId, string code) =>
        new()
        {
            TenantId = tenantId,
            HostelId = hostelId,
            BranchCode = code,
            BranchName = $"{code} Branch",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

    private static HostelDbContext CreateContext(string connectionString) =>
        new(new DbContextOptionsBuilder<HostelDbContext>()
            .UseNpgsql(connectionString)
            .Options);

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
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            var values = new string[reader.FieldCount];
            for (var i = 0; i < reader.FieldCount; i++)
            {
                values[i] = Convert.ToString(reader.GetValue(i))!;
            }

            rows.Add(string.Join('|', values));
        }

        return rows;
    }
}
