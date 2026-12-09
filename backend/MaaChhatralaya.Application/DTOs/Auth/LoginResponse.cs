namespace MaaChhatralaya.Application.DTOs.Auth;

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;

    public string RefreshToken { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public long UserId { get; set; }

    public long TenantId { get; set; }

    public long RoleId { get; set; }
}
