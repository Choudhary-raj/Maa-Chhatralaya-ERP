namespace MaaChhatralaya.Application.DTOs.Auth;

public sealed class RefreshTokenResponse
{
    public string AccessToken { get; set; } = string.Empty;

    public string RefreshToken { get; set; } = string.Empty;
}
