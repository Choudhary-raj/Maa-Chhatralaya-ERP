namespace MaaChhatralaya.Domain.Entities;

public sealed class UserSession
{
    public long UserSessionId { get; set; }

    public long UserId { get; set; }

    public long TenantId { get; set; }

    public long RefreshTokenId { get; set; }

    public string? DeviceName { get; set; }

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime LastSeenAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }
}
