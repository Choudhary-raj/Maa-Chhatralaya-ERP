using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaaChhatralaya.Persistence.Configurations;

public sealed class AttendanceCorrectionConfiguration : IEntityTypeConfiguration<AttendanceCorrection>
{
    public const string VersionIndex = "IX_AttendanceCorrections_TenantId_AttendanceId_Version";

    public void Configure(EntityTypeBuilder<AttendanceCorrection> builder)
    {
        builder.ToTable("AttendanceCorrections");
        builder.HasKey(item => item.AttendanceCorrectionId);
        builder.Property(item => item.OldRemarks).IsRequired();
        builder.Property(item => item.NewRemarks).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(AttendanceCorrection.MaxReasonLength).IsRequired();
        builder.Property(item => item.TimeZoneAtCorrection).HasMaxLength(Hostel.MaxTimeZoneLength);
        builder.HasIndex(item => new { item.TenantId, item.AttendanceId, item.Version })
            .IsUnique()
            .HasDatabaseName(VersionIndex);
        builder.HasOne<Attendance>().WithMany()
            .HasForeignKey(item => new { item.TenantId, item.AttendanceId })
            .HasPrincipalKey(item => new { item.TenantId, item.AttendanceId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
