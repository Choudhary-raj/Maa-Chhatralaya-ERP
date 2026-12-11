using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Security;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class SecuritySettingsService : ISecuritySettingsService
{
    private readonly IAuditLogService _auditLogService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserService _userService;

    public SecuritySettingsService(
        IAuditLogService auditLogService,
        ICurrentUserService currentUserService,
        IRefreshTokenRepository refreshTokenRepository,
        IUserService userService)
    {
        _auditLogService = auditLogService;
        _currentUserService = currentUserService;
        _refreshTokenRepository = refreshTokenRepository;
        _userService = userService;
    }

    public async Task<SecurityProfileResponse?> GetProfileAsync()
    {
        var user = await _userService.GetByIdAsync(
            _currentUserService.UserId);
        if (user is null)
        {
            return null;
        }

        var nowUtc = DateTime.UtcNow;
        return new SecurityProfileResponse
        {
            LastPasswordChangeUtc = user.LastPasswordChangeUtc,
            AccountLocked = user.LockoutEndAtUtc > nowUtc,
            FailedLoginAttempts = user.AccessFailedCount,
            ActiveSessionCount =
                await _refreshTokenRepository.GetActiveSessionCountAsync(
                    user.UserId,
                    user.TenantId,
                    nowUtc)
        };
    }

    public async Task<bool> ChangePasswordAsync(
        string currentPassword,
        string newPassword)
    {
        var userId = _currentUserService.UserId;
        var tenantId = _currentUserService.TenantId;
        if (userId <= 0 || tenantId <= 0)
        {
            return false;
        }

        var changed = await _userService.ChangePasswordAsync(
            userId,
            tenantId,
            currentPassword,
            newPassword);
        if (!changed)
        {
            return false;
        }

        await _auditLogService.LogAsync(
            "Security",
            "PasswordChanged",
            "User",
            userId,
            "Password changed; refresh tokens and active sessions were revoked.");
        return true;
    }

    public async Task<IReadOnlyList<UserSessionResponse>>
        GetActiveSessionsAsync()
    {
        var userId = _currentUserService.UserId;
        var tenantId = _currentUserService.TenantId;
        if (userId <= 0 || tenantId <= 0)
        {
            return Array.Empty<UserSessionResponse>();
        }

        var sessions = await _refreshTokenRepository.GetActiveSessionsAsync(
            userId,
            tenantId,
            DateTime.UtcNow);
        var currentSessionId = _currentUserService.SessionId;

        return sessions.Select(session => new UserSessionResponse
        {
            UserSessionId = session.UserSessionId,
            DeviceName = session.DeviceName,
            IpAddress = session.IpAddress,
            UserAgent = session.UserAgent,
            CreatedAtUtc = session.CreatedAtUtc,
            LastSeenAtUtc = session.LastSeenAtUtc,
            IsCurrent = session.UserSessionId == currentSessionId
        }).ToArray();
    }

    public async Task<bool> RevokeSessionAsync(long userSessionId)
    {
        var userId = _currentUserService.UserId;
        var tenantId = _currentUserService.TenantId;
        if (userId <= 0 || tenantId <= 0 || userSessionId <= 0)
        {
            return false;
        }

        var revoked = await _refreshTokenRepository.RevokeSessionAsync(
            userId,
            tenantId,
            userSessionId,
            DateTime.UtcNow);
        if (!revoked)
        {
            return false;
        }

        await _auditLogService.LogAsync(
            "Security",
            "SessionRevoked",
            "UserSession",
            userSessionId,
            "User revoked an active session.");
        return true;
    }

    public async Task<bool> RevokeAllOtherSessionsAsync()
    {
        var userId = _currentUserService.UserId;
        var tenantId = _currentUserService.TenantId;
        var currentSessionId = _currentUserService.SessionId;
        if (userId <= 0 || tenantId <= 0 || currentSessionId <= 0)
        {
            return false;
        }

        var revokedCount = await _refreshTokenRepository
            .RevokeAllExceptSessionAsync(
                userId,
                tenantId,
                currentSessionId,
                DateTime.UtcNow);
        if (revokedCount is null)
        {
            return false;
        }

        await _auditLogService.LogAsync(
            "Security",
            "AllSessionsRevoked",
            "User",
            userId,
            $"All other active sessions were revoked. Count: {revokedCount.Value}.");
        return true;
    }

    public async Task<bool> RevokeAllSessionsAsync()
    {
        var userId = _currentUserService.UserId;
        var tenantId = _currentUserService.TenantId;
        if (userId <= 0 || tenantId <= 0)
        {
            return false;
        }

        await _refreshTokenRepository.RevokeAllForUserAsync(
            userId,
            tenantId,
            DateTime.UtcNow);

        await _auditLogService.LogAsync(
            "Security",
            "AllSessionsRevoked",
            "User",
            userId,
            "All active sessions, including the current session, were revoked.");
        return true;
    }

    public Task<bool> IsCurrentSessionActiveAsync()
    {
        var userId = _currentUserService.UserId;
        var tenantId = _currentUserService.TenantId;
        var sessionId = _currentUserService.SessionId;
        if (userId <= 0 || tenantId <= 0 || sessionId <= 0)
        {
            return Task.FromResult(false);
        }

        return _refreshTokenRepository.IsActiveSessionAsync(
            userId,
            tenantId,
            sessionId,
            DateTime.UtcNow);
    }
}
