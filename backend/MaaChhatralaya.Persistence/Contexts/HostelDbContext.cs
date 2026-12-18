using Microsoft.EntityFrameworkCore;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Persistence.Contexts;

public class HostelDbContext : DbContext
{
    private static readonly ITenantExecutionContext NoTenantExecutionContext =
        new NoTenantContext();

    private readonly ITenantExecutionContext _tenantExecutionContext;

    public HostelDbContext(DbContextOptions<HostelDbContext> options)
        : this(options, NoTenantExecutionContext)
    {
    }

    public HostelDbContext(
        DbContextOptions<HostelDbContext> options,
        ITenantExecutionContext tenantExecutionContext)
        : base(options)
    {
        _tenantExecutionContext = tenantExecutionContext;
    }

    public long CurrentTenantId => _tenantExecutionContext.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(HostelDbContext).Assembly);

        modelBuilder.Entity<Student>()
            .Property(entity => entity.StudentCode)
            .HasMaxLength(44)
            .IsRequired();
        modelBuilder.Entity<Student>()
            .HasIndex(entity => new { entity.TenantId, entity.StudentCode })
            .IsUnique();

        modelBuilder.Entity<NumberSeries>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Bed>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<AuditLog>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Attendance>()
            .Property(entity => entity.Version)
            .IsConcurrencyToken();
        modelBuilder.Entity<AttendanceCorrection>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Attendance>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<UserAccessScope>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Branch>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Notification>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<InventoryItem>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Room>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Student>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Staff>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<BedAllocation>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Hostel>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Wing>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Floor>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<StudentFeeAssignment>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<AssignmentOwnership>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<BalanceTransfer>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<BalanceTransferLine>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<FeeTransaction>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<PaymentAllocation>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<RecoveryCase>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Complaint>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<FeeStructure>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);
        modelBuilder.Entity<Visitor>()
            .HasQueryFilter(entity =>
                CurrentTenantId > 0 &&
                entity.TenantId == CurrentTenantId);

        base.OnModelCreating(modelBuilder);
    }

    private sealed class NoTenantContext : ITenantExecutionContext
    {
        public long TenantId => 0;
    }

    public DbSet<NumberSeries> NumberSeries => Set<NumberSeries>();

    public DbSet<Staff> Staff => Set<Staff>();

    public DbSet<Tenant> Tenants => Set<Tenant>();

public DbSet<SystemRole> SystemRoles => Set<SystemRole>();

public DbSet<User> Users => Set<User>();

public DbSet<Branch> Branches => Set<Branch>();

public DbSet<Wing> Wings => Set<Wing>();

public DbSet<Floor> Floors => Set<Floor>();

public DbSet<Room> Rooms { get; set; }

public DbSet<Hostel> Hostels { get; set; }

public DbSet<Bed> Beds { get; set; }

public DbSet<Student> Students { get; set; }

public DbSet<BedAllocation> BedAllocations { get; set; }

public DbSet<FeeTransaction> FeeTransactions { get; set; }

public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();

public DbSet<AssignmentOwnership> AssignmentOwnerships => Set<AssignmentOwnership>();

public DbSet<BalanceTransfer> BalanceTransfers => Set<BalanceTransfer>();

public DbSet<BalanceTransferLine> BalanceTransferLines => Set<BalanceTransferLine>();

public DbSet<RolePermissionGrant> RolePermissionGrants => Set<RolePermissionGrant>();

public DbSet<PermissionDefinition> PermissionDefinitions => Set<PermissionDefinition>();

public DbSet<StudentFeeAssignment>
    StudentFeeAssignments { get; set; }
public DbSet<FeeStructure> FeeStructures { get; set; }

public DbSet<Attendance> Attendances { get; set; }

public DbSet<AttendanceCorrection> AttendanceCorrections => Set<AttendanceCorrection>();

public DbSet<UserAccessScope> UserAccessScopes => Set<UserAccessScope>();

public DbSet<Visitor> Visitors { get; set; }

public DbSet<Complaint> Complaints { get; set; }

public DbSet<InventoryItem> InventoryItems { get; set; }

public DbSet<AuditLog> AuditLogs { get; set; }

public DbSet<Notification> Notifications { get; set; }

public DbSet<RecoveryCase>
    RecoveryCases { get; set; }

public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

public DbSet<PasswordResetToken> PasswordResetTokens =>
    Set<PasswordResetToken>();

public DbSet<UserSession> UserSessions => Set<UserSession>();

public DbSet<SubscriptionPlan> SubscriptionPlans =>
    Set<SubscriptionPlan>();

public DbSet<TenantSubscription> TenantSubscriptions =>
    Set<TenantSubscription>();

}