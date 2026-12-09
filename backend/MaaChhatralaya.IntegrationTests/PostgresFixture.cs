using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using Testcontainers.PostgreSql;
using Xunit;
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

    public TestData Data { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using (var context = CreateDbContext())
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
                    SchemasToInclude = new[] { "public" }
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

    public HostelDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<HostelDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;

        return new HostelDbContext(options);
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}
