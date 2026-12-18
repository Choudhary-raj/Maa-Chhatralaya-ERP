using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using Respawn.Graph;
using System.Security.Cryptography;
using Testcontainers.PostgreSql;
using Xunit;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.IntegrationTests;

[CollectionDefinition(CollectionName, DisableParallelization = true)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string CollectionName = "PostgreSQL integration tests";
}

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("maa_chhatralaya_integration")
            .WithUsername("postgres")
            .WithPassword("integration-test-password")
            .Build();

    private Respawner? _respawner;

    public string ConnectionString => _container.GetConnectionString();

    public string RuntimeConnectionString { get; private set; } = null!;

    public string MigrationConnectionString { get; private set; } = null!;

    public TestData Data { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using (var context = CreateDbContext())
        {
            await context.Database.MigrateAsync(
                "20261209190708_AddSubscriptionFoundation");
        }

        await ProvisionS004RolesAsync();

        await using (var context = CreateDbContext(MigrationConnectionString))
        {
            await context.Database.MigrateAsync();
        }

        await using (var connection = new NpgsqlConnection(ConnectionString))
        {
            await connection.OpenAsync();
            _respawner = await Respawner.CreateAsync(
                connection,
                new RespawnerOptions
                {
                    DbAdapter = DbAdapter.Postgres,
                    SchemasToInclude = new[] { "public" },
                    TablesToIgnore = new[] { new Table("public", "__EFMigrationsHistory") }
                });
        }

        await ResetAndSeedAsync();
    }

    public async Task ResetAndSeedAsync()
    {
        await using (var connection = new NpgsqlConnection(ConnectionString))
        {
            await connection.OpenAsync();
            await _respawner!.ResetAsync(connection);
        }

        // A test may drop the active-allocation indexes to seed corrupt legacy data; the table is empty
        // again here, so every test starts with the indexes in place.
        await ExecuteAsync(ConnectionString,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"UX_BedAllocations_Bed_Active\" ON public.\"BedAllocations\" (\"BedId\") WHERE \"IsActive\" = TRUE; " +
            "CREATE UNIQUE INDEX IF NOT EXISTS \"UX_BedAllocations_Student_Active\" ON public.\"BedAllocations\" (\"StudentId\") WHERE \"IsActive\" = TRUE;");

        Data = await TestDataSeeder.SeedAsync(ConnectionString);
    }

    /// <summary>Simulates legacy data that predates the active-allocation indexes. Restored by the next reset.</summary>
    public Task AllowDuplicateActiveAllocationsAsync() => ExecuteAsync(ConnectionString,
        "DROP INDEX IF EXISTS public.\"UX_BedAllocations_Bed_Active\"; DROP INDEX IF EXISTS public.\"UX_BedAllocations_Student_Active\";");

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task ProvisionStudentSeriesAsync(long tenantId, string prefix = "MCH")
    {
        await using var context = CreateDbContextForTenant(tenantId);
        context.NumberSeries.Add(new NumberSeries
        {
            TenantId = tenantId,
            IdentifierType = IdentifierType.Student,
            Prefix = prefix
        });
        await context.SaveChangesAsync();
    }

    public async Task<long> LinkBranchToHostelAsync(long tenantId, long branchId, bool hostelActive = true)
    {
        await using var context = CreateDbContextForTenant(tenantId);
        var hostel = new Hostel
        {
            TenantId = tenantId, HostelName = $"Linked Hostel {branchId}", HostelCode = $"LINK-{branchId}",
            Address = "x", IsActive = true, CreatedAt = DateTime.UtcNow
        };
        context.Hostels.Add(hostel);
        await context.SaveChangesAsync();
        // IsActive has a database default of true, so an inactive hostel is set after the insert.
        await context.Hostels.Where(item => item.HostelId == hostel.HostelId)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, hostelActive));
        await context.Branches.Where(item => item.BranchId == branchId && item.TenantId == tenantId)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.HostelId, hostel.HostelId));
        return hostel.HostelId;
    }

    /// <summary>Removes the seeded "today" row so a test can mark that student itself.</summary>
    public async Task ClearAttendanceAsync(long studentId)
    {
        await using var context = CreateDbContext();
        await context.Attendances.IgnoreQueryFilters()
            .Where(item => item.StudentId == studentId)
            .ExecuteDeleteAsync();
    }

    /// <summary>Adds a student with their own branch, room and bed. The branch has no hostel yet.</summary>
    public async Task<(long StudentId, long BranchId)> AddStudentAsync(long tenantId)
    {
        await using var context = CreateDbContextForTenant(tenantId);
        var now = DateTime.UtcNow;
        var branch = new Branch
        {
            TenantId = tenantId, BranchCode = "SECOND", BranchName = "Second", IsActive = true, CreatedAt = now
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        var room = new Room
        {
            TenantId = tenantId, BranchId = branch.BranchId, RoomNumber = "S-1", Capacity = 1,
            IsActive = true, CreatedAt = now
        };
        context.Rooms.Add(room);
        await context.SaveChangesAsync();
        var bed = new Bed
        {
            TenantId = tenantId, RoomId = room.RoomId, BedNumber = "S-1-1", IsOccupied = true,
            IsActive = true, CreatedAt = now
        };
        context.Beds.Add(bed);
        await context.SaveChangesAsync();
        var student = new Student
        {
            TenantId = tenantId, StudentCode = "SECOND-1", BranchId = branch.BranchId, RoomId = room.RoomId,
            BedId = bed.BedId, FullName = "Second Student", MobileNumber = "9000000123",
            Email = "second@integration.test", Address = "x", IsActive = true, CreatedAt = now
        };
        context.Students.Add(student);
        await context.SaveChangesAsync();
        return (student.StudentId, branch.BranchId);
    }

    public HostelDbContext CreateDbContext(string? connectionString = null)
    {
        var tenantId = Data is null ? 0 : Data.TenantA.TenantId;
        return CreateDbContextForTenant(tenantId, connectionString);
    }

    public HostelDbContext CreateDbContextForTenant(
        long tenantId,
        string? connectionString = null)
    {
        var options = new DbContextOptionsBuilder<HostelDbContext>()
            .UseNpgsql(connectionString ?? ConnectionString)
            .Options;

        return new HostelDbContext(
            options,
            new TestTenantExecutionContext(tenantId));
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    private async Task ProvisionS004RolesAsync()
    {
        var runtimePassword = CreateEphemeralPassword();
        var migrationPassword = CreateEphemeralPassword();

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using (var command = new NpgsqlCommand(
            "CREATE EXTENSION IF NOT EXISTS btree_gist WITH SCHEMA public;",
            connection))
        {
            await command.ExecuteNonQueryAsync();
        }

        await using (var command = new NpgsqlCommand(
            $"""
            CREATE ROLE maa_chhatralaya_app
                LOGIN PASSWORD '{runtimePassword}'
                NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT
                NOBYPASSRLS NOREPLICATION;
            CREATE ROLE maa_chhatralaya_migrator
                LOGIN PASSWORD '{migrationPassword}'
                NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT
                NOBYPASSRLS NOREPLICATION;
            GRANT CONNECT ON DATABASE maa_chhatralaya_integration
                TO maa_chhatralaya_app, maa_chhatralaya_migrator;
            REVOKE ALL ON SCHEMA public FROM maa_chhatralaya_app;
            GRANT USAGE ON SCHEMA public TO maa_chhatralaya_app;
            GRANT USAGE, CREATE ON SCHEMA public TO maa_chhatralaya_migrator;
            GRANT SELECT, INSERT, UPDATE ON TABLE public."__EFMigrationsHistory"
                TO maa_chhatralaya_migrator;
            GRANT REFERENCES ("TenantId") ON TABLE public.tenants
                TO maa_chhatralaya_migrator;
            GRANT SELECT ON TABLE public.system_roles TO maa_chhatralaya_migrator;
            GRANT REFERENCES ("RoleId") ON TABLE public.system_roles TO maa_chhatralaya_migrator;
            ALTER TABLE public.system_roles OWNER TO maa_chhatralaya_migrator;
            ALTER TABLE public."Students" OWNER TO maa_chhatralaya_migrator;
            ALTER TABLE public."FeeTransactions" OWNER TO maa_chhatralaya_migrator;
            ALTER TABLE public."StudentFeeAssignments" OWNER TO maa_chhatralaya_migrator;
            ALTER TABLE public."Hostels" OWNER TO maa_chhatralaya_migrator;
            ALTER TABLE public."Attendances" OWNER TO maa_chhatralaya_migrator;
            ALTER TABLE public.branches OWNER TO maa_chhatralaya_migrator;
            ALTER TABLE public."Rooms" OWNER TO maa_chhatralaya_migrator;
            ALTER TABLE public.users OWNER TO maa_chhatralaya_migrator;
            ALTER TABLE public.tenants OWNER TO maa_chhatralaya_migrator;
            ALTER TABLE public."BedAllocations" OWNER TO maa_chhatralaya_migrator;
            ALTER DEFAULT PRIVILEGES FOR ROLE maa_chhatralaya_migrator
                IN SCHEMA public GRANT USAGE ON TYPES
                TO maa_chhatralaya_app;
            ALTER DEFAULT PRIVILEGES FOR ROLE maa_chhatralaya_migrator
                IN SCHEMA public GRANT EXECUTE ON FUNCTIONS
                TO maa_chhatralaya_app;
            """,
            connection))
        {
            await command.ExecuteNonQueryAsync();
        }

        var runtime = new NpgsqlConnectionStringBuilder(ConnectionString)
        {
            Username = "maa_chhatralaya_app",
            Password = runtimePassword
        };
        RuntimeConnectionString = runtime.ConnectionString;

        var migrator = new NpgsqlConnectionStringBuilder(ConnectionString)
        {
            Username = "maa_chhatralaya_migrator",
            Password = migrationPassword
        };
        MigrationConnectionString = migrator.ConnectionString;
    }

    private static string CreateEphemeralPassword() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private sealed class TestTenantExecutionContext(long tenantId)
        : ITenantExecutionContext
    {
        public long TenantId { get; } = tenantId;
    }
}
