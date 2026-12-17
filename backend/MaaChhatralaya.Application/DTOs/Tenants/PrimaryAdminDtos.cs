using System.ComponentModel.DataAnnotations;

namespace MaaChhatralaya.Application.DTOs.Tenants;

public sealed class SetPrimaryAdminRequest
{
    [Range(typeof(long), "1", "9223372036854775807")]
    public long UserId { get; set; }

    /// <summary>The Primary ADMIN the caller last read; null when none was designated.</summary>
    public long? ExpectedPrimaryAdminUserId { get; set; }

    [Required]
    [StringLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public sealed record PrimaryAdminResponse(long TenantId, long? PrimaryAdminUserId);

public sealed record PrimaryAdminHistoryEntry(
    string Action, long ActorUserId, long? PreviousUserId, long NewUserId, string Reason, DateTime CreatedAtUtc);
