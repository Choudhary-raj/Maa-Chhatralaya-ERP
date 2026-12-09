namespace MaaChhatralaya.Domain.Entities;

public sealed class RefreshToken
{
    public long RefreshTokenId { get; set; }

    public long UserId { get; set; }

    public long TenantId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public Guid FamilyId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public long? ReplacedByRefreshTokenId { get; set; }
}
