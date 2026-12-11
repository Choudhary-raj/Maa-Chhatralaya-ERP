using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IRefreshTokenRepository
{
    Task<long?> AddAsync(
        RefreshToken refreshToken,
        UserSession userSession,
        long expectedRoleId);

    Task<RefreshToken?> FindByTokenHashAsync(string tokenHash);

    Task<DateTime?> GetFamilyCreatedAtUtcAsync(Guid familyId);

    Task<bool> TryRotateAsync(
        string tokenHash,
        RefreshToken replacement,
        DateTime nowUtc);

    Task<UserSession?> RevokeAsync(string tokenHash, DateTime nowUtc);

    Task RevokeFamilyAsync(Guid familyId, DateTime nowUtc);

    Task RevokeAllForUserAsync(
        long userId,
        long tenantId,
        DateTime nowUtc);

    Task<long?> GetActiveSessionIdForRefreshTokenAsync(
        long refreshTokenId);

    Task<List<UserSession>> GetActiveSessionsAsync(
        long userId,
        long tenantId,
        DateTime nowUtc);

    Task<int> GetActiveSessionCountAsync(
        long userId,
        long tenantId,
        DateTime nowUtc);

    Task<bool> IsActiveSessionAsync(
        long userId,
        long tenantId,
        long userSessionId,
        DateTime nowUtc);

    Task<bool> RevokeSessionAsync(
        long userId,
        long tenantId,
        long userSessionId,
        DateTime nowUtc);

    Task<int?> RevokeAllExceptSessionAsync(
        long userId,
        long tenantId,
        long currentSessionId,
        DateTime nowUtc);
}
