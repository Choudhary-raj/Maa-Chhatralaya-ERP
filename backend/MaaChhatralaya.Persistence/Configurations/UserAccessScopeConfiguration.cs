using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class UserAccessScopeConfiguration : IEntityTypeConfiguration<UserAccessScope>
{
    public const string TableName = "UserAccessScopes";
    public const string ExactlyOneTargetCheck = "CK_UserAccessScopes_ExactlyOneTarget";
    public const string RevocationCheck = "CK_UserAccessScopes_Revocation";
    public const string ActiveHostelIndex = "UX_UserAccessScopes_ActiveHostel";
    public const string ActiveBranchIndex = "UX_UserAccessScopes_ActiveBranch";

    public void Configure(EntityTypeBuilder<UserAccessScope> builder)
    {
        builder.ToTable(TableName, table =>
        {
            table.HasCheckConstraint(ExactlyOneTargetCheck, "num_nonnulls(\"HostelId\", \"BranchId\") = 1");
            table.HasCheckConstraint(RevocationCheck,
                "(\"RevokedAtUtc\" IS NULL AND \"RevokedByUserId\" IS NULL) OR " +
                "(\"RevokedAtUtc\" IS NOT NULL AND \"RevokedByUserId\" IS NOT NULL AND \"RevokedAtUtc\" >= \"GrantedAtUtc\")");
        });
        builder.HasKey(item => item.UserAccessScopeId);

        // Composite keys tie every user, Hostel and Branch to the row's tenant at the database level.
        // A global role has no TenantId, so the role is checked by the migration's trigger instead.
        builder.HasOne<User>().WithMany()
            .HasForeignKey(item => new { item.TenantId, item.UserId })
            .HasPrincipalKey(item => new { item.TenantId, item.UserId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(item => new { item.TenantId, item.GrantedByUserId })
            .HasPrincipalKey(item => new { item.TenantId, item.UserId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(item => new { item.TenantId, item.RevokedByUserId })
            .HasPrincipalKey(item => new { item.TenantId, item.UserId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SystemRole>().WithMany()
            .HasForeignKey(item => item.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Hostel>().WithMany()
            .HasForeignKey(item => new { item.TenantId, item.HostelId })
            .HasPrincipalKey(item => new { item.TenantId, item.HostelId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>().WithMany()
            .HasForeignKey(item => new { item.TenantId, item.BranchId })
            .HasPrincipalKey(item => new { item.TenantId, item.BranchId })
            .OnDelete(DeleteBehavior.Restrict);

        // Only active scopes must be unique; revoked rows stay as history and allow a re-grant.
        builder.HasIndex(item => new { item.TenantId, item.UserId, item.RoleId, item.HostelId })
            .IsUnique()
            .HasFilter("\"HostelId\" IS NOT NULL AND \"RevokedAtUtc\" IS NULL")
            .HasDatabaseName(ActiveHostelIndex);
        builder.HasIndex(item => new { item.TenantId, item.UserId, item.RoleId, item.BranchId })
            .IsUnique()
            .HasFilter("\"BranchId\" IS NOT NULL AND \"RevokedAtUtc\" IS NULL")
            .HasDatabaseName(ActiveBranchIndex);
    }
}
