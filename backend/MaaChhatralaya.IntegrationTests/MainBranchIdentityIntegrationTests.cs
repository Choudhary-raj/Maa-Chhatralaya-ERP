using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class MainBranchIdentityIntegrationTests(PostgresFixture fixture)
{
    private const string UniqueIndexName =
        "UX_branches_TenantId_HostelId_MainBranch";

    [Fact]
    public async Task Main_branch_is_unique_per_hostel()
    {
        await fixture.ResetAndSeedAsync();
        var tenantId = fixture.Data.TenantA.TenantId;
        var firstHostelId = await AddHostelAsync(tenantId, "First");
        var secondHostelId = await AddHostelAsync(tenantId, "Second");
        await AddBranchAsync(tenantId, firstHostelId, "MAIN");
        await AddBranchAsync(tenantId, secondHostelId, "MAIN");

        await using var context = fixture.CreateDbContext();
        context.Branches.Add(
            NewBranch(tenantId, firstHostelId, "DUPLICATE", isMainBranch: true));
        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());

        var postgres = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres.SqlState);
        Assert.Equal(UniqueIndexName, postgres.ConstraintName);
    }

    [Fact]
    public async Task Main_branch_requires_a_hostel_and_regular_branches_default_to_non_main()
    {
        await fixture.ResetAndSeedAsync();
        var tenantId = fixture.Data.TenantA.TenantId;

        await using (var context = fixture.CreateDbContext())
        {
            context.Branches.Add(NewBranch(tenantId, null, "ORPHAN-MAIN", isMainBranch: true));
            var exception = await Assert.ThrowsAsync<DbUpdateException>(
                () => context.SaveChangesAsync());
            var postgres = Assert.IsType<PostgresException>(exception.InnerException);
            Assert.Equal(PostgresErrorCodes.CheckViolation, postgres.SqlState);
        }

        var hostelId = await AddHostelAsync(tenantId, "Default Branch");
        var value = await QueryScalarAsync(
            fixture.ConnectionString,
            """
            INSERT INTO public.branches
                ("TenantId", "HostelId", "BranchCode", "BranchName", "IsActive", "CreatedAt")
            VALUES
                (@p0, @p1, 'REGULAR', 'Regular Branch', TRUE, now())
            RETURNING "IsMainBranch"
            """,
            tenantId,
            hostelId);

        Assert.Equal("False", value);
    }

    [Fact]
    public async Task Main_branch_cannot_be_demoted_or_moved_but_can_be_renamed()
    {
        await fixture.ResetAndSeedAsync();
        var tenantId = fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelAsync(tenantId, "Original");
        var otherHostelId = await AddHostelAsync(tenantId, "Destination");
        var branchId = await AddBranchAsync(tenantId, hostelId, "MAIN");

        await ExecuteAsync(
            fixture.ConnectionString,
            """
            UPDATE public.branches
            SET "BranchName" = 'Renamed Main Branch'
            WHERE "BranchId" = @p0
            """,
            branchId);
        Assert.Equal(
            "Renamed Main Branch",
            await QueryScalarAsync(
                fixture.ConnectionString,
                """SELECT "BranchName" FROM public.branches WHERE "BranchId" = @p0""",
                branchId));

        var demotion = await Assert.ThrowsAsync<PostgresException>(
            () => ExecuteAsync(
                fixture.ConnectionString,
                """
                UPDATE public.branches
                SET "IsMainBranch" = FALSE
                WHERE "BranchId" = @p0
                """,
                branchId));
        Assert.Equal(PostgresErrorCodes.CheckViolation, demotion.SqlState);

        var move = await Assert.ThrowsAsync<PostgresException>(
            () => ExecuteAsync(
                fixture.ConnectionString,
                """
                UPDATE public.branches
                SET "HostelId" = @p0
                WHERE "BranchId" = @p1
                """,
                otherHostelId,
                branchId));
        Assert.Equal(PostgresErrorCodes.CheckViolation, move.SqlState);
    }

    [Fact]
    public async Task Migration_backfills_existing_branches_as_non_main()
    {
        var databaseName = $"main_branch_{Guid.NewGuid():N}";
        await ExecuteAsync(fixture.ConnectionString, $"CREATE DATABASE {databaseName}");
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            Database = databaseName,
            Pooling = false
        }.ConnectionString;

        try
        {
            await using (var context = CreateContext(connectionString))
            {
                await context.GetService<IMigrator>()
                    .MigrateAsync("20261214181747_AddHostelBranchFoundation");
            }

            await ExecuteAsync(
                connectionString,
                """
                INSERT INTO public.tenants
                    ("TenantId", "TenantCode", "OrganizationName", "BusinessMode",
                     "FlatModeEnabled", "IsActive", "CreatedAt", "UpdatedAt")
                VALUES
                    (901, 'T901', 'Main Branch migration tenant', 'Hostel',
                     FALSE, TRUE, now(), now());
                INSERT INTO public.branches
                    ("TenantId", "BranchCode", "BranchName", "IsActive", "CreatedAt")
                VALUES
                    (901, 'LEGACY', 'Legacy Branch', TRUE, now());
                """);

            await using (var context = CreateContext(connectionString))
            {
                await context.GetService<IMigrator>().MigrateAsync();
            }

            Assert.Equal(
                "False",
                await QueryScalarAsync(
                    connectionString,
                    """SELECT "IsMainBranch" FROM public.branches WHERE "BranchCode" = 'LEGACY'"""));
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await ExecuteAsync(
                fixture.ConnectionString,
                $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)");
        }
    }

    private async Task<long> AddHostelAsync(long tenantId, string name)
    {
        await using var context = fixture.CreateDbContext();
        var hostel = new Hostel
        {
            TenantId = tenantId,
            HostelName = $"{name}-{Guid.NewGuid():N}",
            HostelCode = $"H-{Guid.NewGuid():N}",
            Address = "Test address",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Hostels.Add(hostel);
        await context.SaveChangesAsync();
        return hostel.HostelId;
    }

    private async Task<long> AddBranchAsync(long tenantId, long hostelId, string code)
    {
        await using var context = fixture.CreateDbContext();
        var branch = NewBranch(tenantId, hostelId, code, isMainBranch: true);
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        return branch.BranchId;
    }

    private static Branch NewBranch(
        long tenantId,
        long? hostelId,
        string code,
        bool isMainBranch = false) =>
        new()
        {
            TenantId = tenantId,
            HostelId = hostelId,
            BranchCode = code,
            BranchName = $"{code} Branch",
            IsActive = true,
            IsMainBranch = isMainBranch,
            CreatedAt = DateTime.UtcNow
        };

    private static HostelDbContext CreateContext(string connectionString) =>
        new(new DbContextOptionsBuilder<HostelDbContext>()
            .UseNpgsql(connectionString)
            .Options);

    private static async Task ExecuteAsync(
        string connectionString,
        string sql,
        params object[] values)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = CreateCommand(connection, sql, values);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<string> QueryScalarAsync(
        string connectionString,
        string sql,
        params object[] values)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = CreateCommand(connection, sql, values);
        return Convert.ToString(await command.ExecuteScalarAsync())!;
    }

    private static NpgsqlCommand CreateCommand(
        NpgsqlConnection connection,
        string sql,
        object[] values)
    {
        var command = new NpgsqlCommand(sql, connection);
        for (var index = 0; index < values.Length; index++)
        {
            command.Parameters.AddWithValue($"p{index}", values[index]);
        }

        return command;
    }
}
