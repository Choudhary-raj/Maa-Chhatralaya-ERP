using Microsoft.EntityFrameworkCore;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Persistence.Contexts;

public class HostelDbContext : DbContext
{
    public HostelDbContext(DbContextOptions<HostelDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(HostelDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<SystemRole> SystemRoles => Set<SystemRole>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Branch> Branches => Set<Branch>();
}