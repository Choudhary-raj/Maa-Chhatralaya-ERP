using System.Reflection;
using MaaChhatralaya.API.Authorization;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class StructurePermissionMigrationTests
{
    private const string PreviousMigration = "20261216094311_AddWingFloorStructure";
    private const string Migration = "20261216103129_AddStructurePermissions";

    private static readonly string[] ApprovedCodes =
    [
        "structure.view",
        "structure.wing.create",
        "structure.wing.update",
        "structure.wing.deactivate",
        "structure.wing.reactivate",
        "structure.floor.create",
        "structure.floor.update",
        "structure.floor.deactivate",
        "structure.floor.reactivate",
        "structure.room.assign-floor"
    ];

    private readonly PostgresFixture _fixture;

    public StructurePermissionMigrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Migration_adds_catalog_and_grants_only_global_admin_roles_and_is_rerunnable()
    {
        var databaseName = $"structure_permission_migration_{Guid.NewGuid():N}";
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
                INSERT INTO system_roles
                    ("RoleId", "TenantId", "RoleCode", "RoleName", "Permissions", "IsSystemRole", "CreatedAt")
                VALUES
                    (9001, NULL, 'ADMIN', 'Admin', '{}', TRUE, now()),
                    (9002, NULL, 'SUPER_ADMIN', 'Super Admin', '{}', TRUE, now()),
                    (9003, NULL, 'ACCOUNTANT', 'Accountant', '{}', TRUE, now()),
                    (9004, NULL, 'WARDEN', 'Warden', '{}', TRUE, now()),
                    (9005, NULL, 'STUDENT', 'Student', '{}', TRUE, now()),
                    (9006, NULL, 'ADMIN', 'Custom Admin', '{}', FALSE, now());

                INSERT INTO "PermissionDefinitions" ("Code", "Description", "CreatedAt")
                VALUES
                    ('finance.balance-transfer', 'Transfer outstanding balances', now()),
                    ('finance.reporting.read', 'Read financial reports', now()),
                    ('rbac.roles.manage', 'Manage tenant roles and permissions', now())
                ON CONFLICT DO NOTHING;

                INSERT INTO "RolePermissionGrants" ("RoleId", "TenantId", "PermissionCode")
                VALUES
                    (9001, NULL, 'finance.reporting.read'),
                    (9002, NULL, 'rbac.roles.manage'),
                    (9003, NULL, 'finance.balance-transfer'),
                    (9002, NULL, 'structure.view');
                """);
            var existingGrants = await QueryAsync(
                connectionString,
                """
                SELECT "RoleId"::text || '|' || "PermissionCode"
                FROM "RolePermissionGrants"
                WHERE "PermissionCode" NOT LIKE 'structure.%'
                ORDER BY "RoleId", "PermissionCode"
                """);
            Assert.Equal(3, existingGrants.Count);

            await using (var context = CreateContext(connectionString))
            {
                await context.Database.MigrateAsync();
            }

            await AssertStructurePermissionStateAsync(connectionString, existingGrants);

            await ExecuteAsync(
                connectionString,
                $"DELETE FROM \"__EFMigrationsHistory\" WHERE \"MigrationId\" = '{Migration}'");
            await using (var context = CreateContext(connectionString))
            {
                await context.Database.MigrateAsync();
            }

            await AssertStructurePermissionStateAsync(connectionString, existingGrants);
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
    public async Task Authorization_policies_are_registered_for_every_structure_permission()
    {
        await using var factory = new ApiFactory(_fixture.ConnectionString);
        var provider = factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();

        foreach (var code in ApprovedCodes)
        {
            var policy = await provider.GetPolicyAsync(code);

            Assert.NotNull(policy);
            Assert.Contains(policy!.Requirements, item => item is DenyAnonymousAuthorizationRequirement);
            var requirement = Assert.Single(policy.Requirements.OfType<PermissionRequirement>());
            Assert.Equal(code, requirement.Permission);
        }
    }

    [Fact]
    public void Permission_codes_match_the_approved_structure_permissions()
    {
        var constants = typeof(PermissionCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Where(code => code.StartsWith("structure.", StringComparison.Ordinal))
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(ApprovedCodes.Order(StringComparer.Ordinal), constants);
        Assert.Equal(ApprovedCodes, PermissionCodes.StructurePermissions);
    }

    [Fact]
    public async Task Model_snapshot_has_no_pending_changes_after_structure_permissions()
    {
        await using var context = _fixture.CreateDbContext();

        Assert.False(context.Database.HasPendingModelChanges());
        Assert.Contains(Migration, context.Database.GetMigrations());
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
    }

    private static async Task AssertStructurePermissionStateAsync(
        string connectionString, List<string> existingGrants)
    {
        var catalog = await QueryAsync(
            connectionString,
            """
            SELECT "Code" FROM "PermissionDefinitions"
            WHERE "Code" LIKE 'structure.%'
            ORDER BY "Code"
            """);
        Assert.Equal(ApprovedCodes.Order(StringComparer.Ordinal), catalog);
        Assert.Equal(
            ["19"],
            await QueryAsync(connectionString, "SELECT count(*) FROM \"PermissionDefinitions\""));

        var grants = await QueryAsync(
            connectionString,
            """
            SELECT "RoleId"::text || '|' || "PermissionCode" || '|' || ("TenantId" IS NULL)::text
            FROM "RolePermissionGrants"
            WHERE "PermissionCode" LIKE 'structure.%'
            ORDER BY "RoleId", "PermissionCode"
            """);
        var expected = new[] { 9001L, 9002L }
            .SelectMany(roleId => ApprovedCodes
                .Order(StringComparer.Ordinal)
                .Select(code => $"{roleId}|{code}|true"))
            .ToArray();
        Assert.Equal(20, grants.Count);
        Assert.Equal(expected, grants);

        var preserved = await QueryAsync(
            connectionString,
            """
            SELECT "RoleId"::text || '|' || "PermissionCode"
            FROM "RolePermissionGrants"
            WHERE "PermissionCode" NOT LIKE 'structure.%' AND "PermissionCode" NOT LIKE 'attendance.%'
              AND "PermissionCode" NOT IN ('staff.view', 'student.view')
            ORDER BY "RoleId", "PermissionCode"
            """);
        Assert.Equal(existingGrants, preserved);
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
