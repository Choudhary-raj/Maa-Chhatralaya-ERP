namespace MaaChhatralaya.Domain.Entities;

public class User
{
    public long UserId { get; set; }

    public long TenantId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string PasswordHash { get; set; } = string.Empty;

    public long RoleId { get; set; }

    public SystemRole? Role { get; set; }

    public bool IsActive { get; set; }

    public int AccessFailedCount { get; set; }

    public DateTime? LockoutEndAtUtc { get; set; }

    public DateTime? LastPasswordChangeUtc { get; set; }

    public DateTime CreatedAt { get; set; }
}