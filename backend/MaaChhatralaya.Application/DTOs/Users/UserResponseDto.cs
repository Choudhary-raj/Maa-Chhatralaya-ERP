using MaaChhatralaya.Application.DTOs.Users;
namespace MaaChhatralaya.Application.DTOs.Users;

public sealed class UserResponseDto
{
    public long UserId { get; set; }

    public long TenantId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public long RoleId { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}