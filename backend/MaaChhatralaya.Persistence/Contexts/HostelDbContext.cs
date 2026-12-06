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

    public DbSet<Room> Rooms { get; set; }

    public DbSet<Bed> Beds { get; set; }

    public DbSet<Student> Students { get; set; }

    public DbSet<BedAllocation> BedAllocations { get; set; }

    public DbSet<FeeTransaction> FeeTransactions
{
    get;
    set;
}
    public DbSet<FeeStructure> FeeStructures { get; set; }

}