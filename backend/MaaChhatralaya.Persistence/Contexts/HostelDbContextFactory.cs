using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MaaChhatralaya.Persistence.Contexts;

public class HostelDbContextFactory : IDesignTimeDbContextFactory<HostelDbContext>
{
    public HostelDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<HostelDbContext>();

        optionsBuilder.UseNpgsql(
            "Host=localhost;Port=5432;Database=MaaChhatralayaDb;Username=postgres;Password=postgres");

        return new HostelDbContext(optionsBuilder.Options);
    }
}