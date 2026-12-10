using System.Security.Cryptography;
using System.Text;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Auth;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class RefreshTokenService : IRefreshTokenService
{
    private static readonly TimeSpan RefreshTokenLifetime =
        TimeSpan.FromDays(7);
    private static readonly TimeSpan AbsoluteLifetime =
        TimeSpan.FromDays(30);
    private const int RefreshTokenBytes = 64;

    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserRepository _userRepository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IAuditLogService _auditLogService;

    public RefreshTokenService(
        IRefreshTokenRepository refreshTokenRepository,
        IUserRepository userRepository,
        IJwtTokenService jwtTokenService,
        IAuditLogService auditLogService)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _userRepository = userRepository;
        _jwtTokenService = jwtTokenService;
        _auditLogService = auditLogService;
    }

    public async Task<RefreshTokenIssueResult?> IssueAsync(
        User user,
        string deviceName,
        string? ipAddress,
        string? userAgent)
    {
        var nowUtc = DateTime.UtcNow;
        var token = GenerateToken();

        var refreshToken = new RefreshToken
        {
            UserId = user.UserId,
            TenantId = user.TenantId,
            TokenHash = HashToken(token),
            FamilyId = Guid.NewGuid(),
            CreatedAtUtc = nowUtc,
            ExpiresAtUtc = nowUtc.Add(RefreshTokenLifetime)
        };
        var sessionId = await _refreshTokenRepository.AddAsync(
            refreshToken,
            new UserSession
            {
                UserId = user.UserId,
                TenantId = user.TenantId,
                DeviceName = deviceName,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                CreatedAtUtc = nowUtc,
                LastSeenAtUtc = nowUtc
            },
            user.RoleId);

        return sessionId is null
            ? null
            : new RefreshTokenIssueResult
            {
                RefreshToken = token,
                UserSessionId = sessionId.Value
            };
    }

    public async Task<RefreshTokenResponse?> RefreshAsync(
        string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken) ||
            refreshToken.Length > 256)
        {
            return null;
        }

        var tokenHash = HashToken(refreshToken);
        var current = await _refreshTokenRepository
            .FindByTokenHashAsync(tokenHash);

        if (current is null)
        {
            return null;
        }

        var nowUtc = DateTime.UtcNow;

        if (current.RevokedAtUtc is not null)
        {
            await _refreshTokenRepository.RevokeFamilyAsync(
                current.FamilyId,
                nowUtc);
            return null;
        }

        if (current.ExpiresAtUtc <= nowUtc)
        {
            await _refreshTokenRepository.RevokeFamilyAsync(
                current.FamilyId,
                nowUtc);
            return null;
        }

        var familyCreatedAtUtc = await _refreshTokenRepository
            .GetFamilyCreatedAtUtcAsync(current.FamilyId);

        if (familyCreatedAtUtc is null ||
            familyCreatedAtUtc.Value.Add(AbsoluteLifetime) <= nowUtc)
        {
            await _refreshTokenRepository.RevokeFamilyAsync(
                current.FamilyId,
                nowUtc);
            return null;
        }

        var user = await _userRepository.GetByIdAsync(
            current.UserId,
            current.TenantId);

        if (user is null ||
            !user.IsActive ||
            user.Role is null)
        {
            await _refreshTokenRepository.RevokeFamilyAsync(
                current.FamilyId,
                nowUtc);
            return null;
        }

        var sessionId = await _refreshTokenRepository
            .GetActiveSessionIdForRefreshTokenAsync(
                current.RefreshTokenId);
        if (sessionId is null)
        {
            await _refreshTokenRepository.RevokeFamilyAsync(
                current.FamilyId,
                nowUtc);
            return null;
        }

        string accessToken;

        try
        {
            accessToken = _jwtTokenService.GenerateToken(
                user,
                sessionId.Value);
        }
        catch (InvalidOperationException)
        {
            await _refreshTokenRepository.RevokeFamilyAsync(
                current.FamilyId,
                nowUtc);
            return null;
        }

        var replacementToken = GenerateToken();
        var absoluteExpiresAtUtc =
            familyCreatedAtUtc.Value.Add(AbsoluteLifetime);
        var replacementExpiresAtUtc = Min(
            nowUtc.Add(RefreshTokenLifetime),
            absoluteExpiresAtUtc);

        var replacement = new RefreshToken
        {
            UserId = user.UserId,
            TenantId = user.TenantId,
            TokenHash = HashToken(replacementToken),
            FamilyId = current.FamilyId,
            CreatedAtUtc = nowUtc,
            ExpiresAtUtc = replacementExpiresAtUtc
        };

        var rotated = await _refreshTokenRepository.TryRotateAsync(
            tokenHash,
            replacement,
            nowUtc);

        if (!rotated)
        {
            return null;
        }

        return new RefreshTokenResponse
        {
            AccessToken = accessToken,
            RefreshToken = replacementToken
        };
    }

    public async Task<bool> RevokeAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken) ||
            refreshToken.Length > 256)
        {
            return false;
        }

        var revokedSession = await _refreshTokenRepository.RevokeAsync(
            HashToken(refreshToken),
            DateTime.UtcNow);
        if (revokedSession is null)
        {
            return false;
        }

        await _auditLogService.LogForUserAsync(
            revokedSession.UserId,
            revokedSession.TenantId,
            "Security",
            "SessionRevoked",
            "UserSession",
            revokedSession.UserSessionId,
            "User revoked a session using its refresh token.");
        return true;
    }

    public Task RevokeAllForUserAsync(long userId, long tenantId)
    {
        return _refreshTokenRepository.RevokeAllForUserAsync(
            userId,
            tenantId,
            DateTime.UtcNow);
    }

    private static string GenerateToken()
    {
        return Convert.ToBase64String(
                RandomNumberGenerator.GetBytes(RefreshTokenBytes))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string HashToken(string token)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    private static DateTime Min(DateTime first, DateTime second)
    {
        return first <= second ? first : second;
    }
}
