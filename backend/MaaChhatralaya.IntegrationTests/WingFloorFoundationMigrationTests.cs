using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class WingFloorFoundationMigrationTests
{
    private const string PreviousMigration = "20261215175111_LimitHostelCodeForMainBranchCode";
    private const string Migration = "20261216094311_AddWingFloorStructure";

    private readonly PostgresFixture _fixture;

    public WingFloorFoundationMigrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Migration_preserves_existing_rooms_without_assigning_floors()
    {
        var databaseName = $"wing_floor_migration_{Guid.NewGuid():N}";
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
                INSERT INTO "Rooms" ("TenantId", "BranchId", "RoomNumber", "Capacity", "IsActive", "CreatedAt")
                VALUES (901, 902, 'EXISTING-ROOM', 2, TRUE, now())
                """);

            await using (var context = CreateContext(connectionString))
            {
                await context.Database.MigrateAsync();
            }

            var rows = await QueryAsync(
                connectionString,
                """
                SELECT "RoomNumber" || '|' || ("FloorId" IS NULL)::text
                FROM "Rooms"
                WHERE "RoomNumber" = 'EXISTING-ROOM'
                """);
            Assert.Equal(["EXISTING-ROOM|true"], rows);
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
    public async Task Schema_has_optional_room_floor_and_tenant_branch_scoped_foreign_keys()
    {
        var columns = await QueryAsync(
            _fixture.ConnectionString,
            """
            SELECT table_name || '|' || column_name || '|' || is_nullable || '|' || is_generated
            FROM information_schema.columns
            WHERE table_schema = 'public'
              AND ((table_name = 'Rooms' AND column_name IN ('FloorId', 'WingId'))
                OR (table_name = 'Wings' AND column_name = 'NormalizedWingName'))
            ORDER BY table_name, column_name
            """);
        Assert.Equal(
            [
                "Rooms|FloorId|YES|NEVER",
                "Wings|NormalizedWingName|YES|ALWAYS"
            ],
            columns);

        var constraints = await QueryAsync(
            _fixture.ConnectionString,
            """
            SELECT conname || '|' || pg_get_constraintdef(oid)
            FROM pg_constraint
            WHERE conname IN (
                'FK_Wings_branches_TenantId_BranchId',
                'FK_Floors_branches_TenantId_BranchId',
                'FK_Floors_Wings_TenantId_BranchId_WingId',
                'FK_Rooms_Floors_TenantId_BranchId_FloorId')
            ORDER BY conname
            """);
        Assert.Equal(
            [
                "FK_Floors_Wings_TenantId_BranchId_WingId|FOREIGN KEY (\"TenantId\", \"BranchId\", \"WingId\") REFERENCES \"Wings\"(\"TenantId\", \"BranchId\", \"WingId\") ON DELETE RESTRICT",
                "FK_Floors_branches_TenantId_BranchId|FOREIGN KEY (\"TenantId\", \"BranchId\") REFERENCES branches(\"TenantId\", \"BranchId\") ON DELETE RESTRICT",
                "FK_Rooms_Floors_TenantId_BranchId_FloorId|FOREIGN KEY (\"TenantId\", \"BranchId\", \"FloorId\") REFERENCES \"Floors\"(\"TenantId\", \"BranchId\", \"FloorId\") ON DELETE RESTRICT",
                "FK_Wings_branches_TenantId_BranchId|FOREIGN KEY (\"TenantId\", \"BranchId\") REFERENCES branches(\"TenantId\", \"BranchId\") ON DELETE RESTRICT"
            ],
            constraints);

        var indexes = await QueryAsync(
            _fixture.ConnectionString,
            """
            SELECT indexname
            FROM pg_indexes
            WHERE schemaname = 'public'
              AND indexname IN (
                'UX_Wings_TenantId_BranchId_NormalizedWingName',
                'UX_Wings_TenantId_BranchId_WingCode',
                'UX_Floors_TenantId_BranchId_WingId_FloorNumber',
                'UX_Floors_TenantId_BranchId_FloorNumber_NoWing',
                'IX_Rooms_TenantId_FloorId')
            ORDER BY indexname
            """);
        Assert.Equal(
            [
                "IX_Rooms_TenantId_FloorId",
                "UX_Floors_TenantId_BranchId_FloorNumber_NoWing",
                "UX_Floors_TenantId_BranchId_WingId_FloorNumber",
                "UX_Wings_TenantId_BranchId_NormalizedWingName",
                "UX_Wings_TenantId_BranchId_WingCode"
            ],
            indexes);
    }

    [Fact]
    public async Task Wing_name_is_generated_normalized_and_unique_per_branch()
    {
        await _fixture.ResetAndSeedAsync();
        await using var context = _fixture.CreateDbContext();

        context.Wings.Add(new Wing
        {
            TenantId = _fixture.Data.TenantA.TenantId,
            BranchId = _fixture.Data.StudentA.BranchId,
            WingName = "  NORTH   WING ",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var normalized = await context.Wings
            .Select(wing => EF.Property<string>(wing, "NormalizedWingName"))
            .SingleAsync();
        Assert.Equal("north wing", normalized);

        context.Wings.Add(new Wing
        {
            TenantId = _fixture.Data.TenantA.TenantId,
            BranchId = _fixture.Data.StudentA.BranchId,
            WingName = "North Wing",
            IsActive = false,
            CreatedAt = DateTime.UtcNow
        });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
        var postgres = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres.SqlState);
        Assert.Equal("UX_Wings_TenantId_BranchId_NormalizedWingName", postgres.ConstraintName);
    }

    [Fact]
    public async Task Wing_and_floor_queries_are_filtered_to_the_current_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantB.TenantId;
        var wing = new Wing
        {
            TenantId = tenantId,
            BranchId = _fixture.Data.StudentB.BranchId,
            WingName = "Tenant B Wing",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var floor = new Floor
        {
            TenantId = tenantId,
            BranchId = _fixture.Data.StudentB.BranchId,
            WingId = wing.WingId,
            FloorNumber = 1,
            FloorName = "First",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await using (var tenantBContext = _fixture.CreateDbContextForTenant(tenantId))
        {
            tenantBContext.Wings.Add(wing);
            await tenantBContext.SaveChangesAsync();

            floor.WingId = wing.WingId;
            tenantBContext.Floors.Add(floor);
            await tenantBContext.SaveChangesAsync();
        }

        await using var tenantAContext =
            _fixture.CreateDbContextForTenant(_fixture.Data.TenantA.TenantId);
        Assert.False(await tenantAContext.Wings.AnyAsync(item => item.WingId == wing.WingId));
        Assert.False(await tenantAContext.Floors.AnyAsync(item => item.FloorId == floor.FloorId));
    }

    [Fact]
    public async Task Runtime_role_has_required_access_to_wing_and_floor_tables()
    {
        var rows = await QueryAsync(
            _fixture.ConnectionString,
            """
            SELECT
                (has_table_privilege('maa_chhatralaya_app', 'public."Wings"', 'SELECT')
                    AND has_table_privilege('maa_chhatralaya_app', 'public."Wings"', 'INSERT')
                    AND has_table_privilege('maa_chhatralaya_app', 'public."Wings"', 'UPDATE')
                    AND has_sequence_privilege('maa_chhatralaya_app',
                        pg_get_serial_sequence('public."Wings"', 'WingId'), 'USAGE'))::text
                || '|' ||
                (has_table_privilege('maa_chhatralaya_app', 'public."Floors"', 'SELECT')
                    AND has_table_privilege('maa_chhatralaya_app', 'public."Floors"', 'INSERT')
                    AND has_table_privilege('maa_chhatralaya_app', 'public."Floors"', 'UPDATE')
                    AND has_sequence_privilege('maa_chhatralaya_app',
                        pg_get_serial_sequence('public."Floors"', 'FloorId'), 'USAGE'))::text
            """);
        Assert.Equal(["true|true"], rows);
    }

    [Fact]
    public async Task Model_snapshot_matches_the_wing_floor_migration()
    {
        await using var context = _fixture.CreateDbContext();

        Assert.False(context.Database.HasPendingModelChanges());
        Assert.Equal(Migration, context.Database.GetMigrations().Last());
    }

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
            for (var index = 0; index < reader.FieldCount; index++)
            {
                values[index] = Convert.ToString(reader.GetValue(index))!;
            }

            rows.Add(string.Join('|', values));
        }

        return rows;
    }
}
