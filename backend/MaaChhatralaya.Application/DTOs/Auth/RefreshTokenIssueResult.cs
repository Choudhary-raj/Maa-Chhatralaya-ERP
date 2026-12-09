namespace MaaChhatralaya.Application.DTOs.Auth;

public sealed class RefreshTokenIssueResult
{
    public string RefreshToken { get; init; } = string.Empty;

    public long UserSessionId { get; init; }
}
