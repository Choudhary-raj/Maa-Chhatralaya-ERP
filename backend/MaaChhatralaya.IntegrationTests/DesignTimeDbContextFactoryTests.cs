using MaaChhatralaya.Persistence;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[CollectionDefinition(CollectionName, DisableParallelization = true)]
public sealed class DesignTimeFactoryCollection
{
    public const string CollectionName = "Design-time factory environment tests";
}

[Collection(DesignTimeFactoryCollection.CollectionName)]
public sealed class DesignTimeDbContextFactoryTests
{
    private const string MigrationKey = "ConnectionStrings__MigrationConnection";
    private const string RuntimeKey = "ConnectionStrings__DefaultConnection";

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Missing_migration_connection_fails_even_with_runtime_connection(
        string? migrationConnection)
    {
        var oldMigration = Environment.GetEnvironmentVariable(MigrationKey);
        var oldRuntime = Environment.GetEnvironmentVariable(RuntimeKey);
        try
        {
            Environment.SetEnvironmentVariable(MigrationKey, migrationConnection);
            Environment.SetEnvironmentVariable(
                RuntimeKey,
                "Host=127.0.0.1;Port=1;Database=runtime_only");

            var error = Assert.Throws<InvalidOperationException>(() =>
                new HostelDbContextFactory().CreateDbContext(Array.Empty<string>()));

            Assert.Contains(MigrationKey, error.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable(MigrationKey, oldMigration);
            Environment.SetEnvironmentVariable(RuntimeKey, oldRuntime);
        }
    }

    [Fact]
    public void Explicit_migration_connection_is_used()
    {
        const string migrationConnection =
            "Host=127.0.0.1;Port=1;Database=design_time_only";
        var oldMigration = Environment.GetEnvironmentVariable(MigrationKey);
        try
        {
            Environment.SetEnvironmentVariable(MigrationKey, migrationConnection);

            using var context = new HostelDbContextFactory()
                .CreateDbContext(Array.Empty<string>());

            Assert.Equal(migrationConnection, context.Database.GetConnectionString());
        }
        finally
        {
            Environment.SetEnvironmentVariable(MigrationKey, oldMigration);
        }
    }

    [Fact]
    public void Persistence_has_one_design_time_factory_for_hostel_context()
    {
        var factories = typeof(HostelDbContext).Assembly.GetTypes()
            .Where(type =>
                !type.IsAbstract &&
                typeof(IDesignTimeDbContextFactory<HostelDbContext>)
                    .IsAssignableFrom(type));

        Assert.Equal(typeof(HostelDbContextFactory), Assert.Single(factories));
    }
}
