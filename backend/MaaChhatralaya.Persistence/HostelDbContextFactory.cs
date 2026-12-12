using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence;

public class HostelDbContextFactory
    : IDesignTimeDbContextFactory<HostelDbContext>
{
    public HostelDbContext CreateDbContext(
        string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "ConnectionStrings__MigrationConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings__MigrationConnection must be configured for EF design-time operations.");
        }

        var optionsBuilder =
            new DbContextOptionsBuilder<HostelDbContext>();

        optionsBuilder.UseNpgsql(connectionString);

        return new HostelDbContext(
            optionsBuilder.Options);
    }
}