using MaaChhatralaya.Application.DTOs.Auth;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IRefreshTokenService
{
    Task<RefreshTokenIssueResult?> IssueAsync(
        User user,
        string deviceName,
        string? ipAddress,
        string? userAgent);

    Task<RefreshTokenResponse?> RefreshAsync(string refreshToken);

    Task<bool> RevokeAsync(string refreshToken);

    Task RevokeAllForUserAsync(long userId, long tenantId);
}
