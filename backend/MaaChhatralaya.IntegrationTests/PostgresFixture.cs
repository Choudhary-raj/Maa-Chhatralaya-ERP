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

        Data = await TestDataSeeder.SeedAsync(ConnectionString);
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
            ALTER TABLE public.branches OWNER TO maa_chhatralaya_migrator;
            ALTER TABLE public."Rooms" OWNER TO maa_chhatralaya_migrator;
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
