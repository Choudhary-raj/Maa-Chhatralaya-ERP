using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Security;
using MaaChhatralaya.Application.Validators;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace MaaChhatralaya.Application.Services;

public class UserService : IUserService
{
    private const int MaxFailedLoginAttempts = 5;
    private static readonly TimeSpan LoginLockoutDuration =
        TimeSpan.FromMinutes(15);

    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISubscriptionService _subscriptionService;
    private readonly ILogger<UserService> _logger;
    private readonly IRbacAdministrationService _rbac;
    private readonly IAuditLogService _audit;

    public UserService(
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        ISubscriptionService subscriptionService,
        ILogger<UserService> logger,
        IRbacAdministrationService rbac,
        IAuditLogService audit)
    {
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _subscriptionService = subscriptionService;
        _logger = logger;
        _rbac = rbac;
        _audit = audit;
    }

    public async Task<User?> GetByIdAsync(long userId)
    {
        var tenantId = _currentUserService.TenantId;

        return await _userRepository.GetByIdAsync(
            userId,
            tenantId);
    }

    public async Task<User?> GetByUsernameAsync(
        string username)
    {
        return await _userRepository.GetByUsernameAsync(
            username);
    }

    public async Task CreateAsync(User user)
    {
        await CreateCoreAsync(user, false);
    }

    public async Task CreateManagedAsync(User user)
    {
        if (user.TenantId <= 0)
        {
            throw new NotFoundException("Tenant not found.");
        }
        await CreateCoreAsync(user, true);
    }

    private async Task CreateCoreAsync(User user, bool managed)
    {
        if (!PasswordPolicyValidator.IsValid(user.PasswordHash))
        {
            throw new BusinessRuleException(
                PasswordPolicyValidator.ErrorMessage);
        }

        user.PasswordHash =
            PasswordHasher.Hash(
                user.PasswordHash);
        user.LastPasswordChangeUtc ??= DateTime.UtcNow;

        await _subscriptionService.ExecuteCreateWithinQuotaAsync(
            user.TenantId,
            SubscriptionQuota.ActiveUsers,
            async () =>
            {
                if (managed)
                {
                    await _rbac.ValidateUserCreationAsync(user);
                }
                await _userRepository.AddAsync(user);
                if (managed)
                {
                    await _audit.LogForUserAsync(_currentUserService.UserId, user.TenantId,
                        "RBAC", "CreateUserRole", "User", user.UserId,
                        JsonSerializer.Serialize(new { user.RoleId }));
                }
            },
            managed && user.TenantId != _currentUserService.TenantId
                ? _currentUserService.TenantId : null);
    }

public async Task<User?> LoginAsync(
    string username,
    string password)
{
    var user = await _userRepository
        .GetByUsernameAsync(username);

    if (user is null)
    {
        LogLoginFailure("UnknownUser", null, null);
        return null;
    }

    var isValidPassword =
        PasswordHasher.Verify(
            password,
            user.PasswordHash);

    if (!user.IsActive)
    {
        LogLoginFailure("InactiveUser", user.UserId, user.TenantId);
        return null;
    }

    var nowUtc = DateTime.UtcNow;

    if (user.LockoutEndAtUtc > nowUtc)
    {
        LogLoginFailure("LockedOut", user.UserId, user.TenantId);
        return null;
    }

    if (!isValidPassword)
    {
        LogLoginFailure("InvalidPassword", user.UserId, user.TenantId);

        var lockedOut = await _userRepository.RecordFailedLoginAsync(
            user.UserId,
            MaxFailedLoginAttempts,
            nowUtc,
            nowUtc.Add(LoginLockoutDuration));

        if (lockedOut)
        {
            _logger.LogWarning(
                MonitoringEvents.AccountLockedOut,
                "Account locked after repeated failed logins. UserId={UserId} TenantId={TenantId} LockoutMinutes={LockoutMinutes}",
                user.UserId,
                user.TenantId,
                LoginLockoutDuration.TotalMinutes);
        }

        return null;
    }

    if (!await _userRepository.ResetLoginFailuresAsync(
            user.UserId,
            nowUtc))
    {
        LogLoginFailure("LockedOut", user.UserId, user.TenantId);
        return null;
    }

    return user;
}

    // Never include the submitted username or password; they may contain personal data or secrets.
    private void LogLoginFailure(string reason, long? userId, long? tenantId)
    {
        _logger.LogWarning(
            MonitoringEvents.LoginFailed,
            "Login failed. Reason={Reason} UserId={UserId} TenantId={TenantId}",
            reason,
            userId,
            tenantId);
    }

    public async Task AssignRoleAsync(
        long userId,
        long roleId)
    {
        await _rbac.AssignRoleAsync(userId, roleId);
    }

    public async Task<List<User>> GetAllAsync()
    {
        return await _userRepository.GetAllAsync(_currentUserService.TenantId);
    }

    public async Task<bool> UsernameExistsAsync(
        string username)
    {
        var user = await _userRepository
            .GetByUsernameAsync(username);

        return user is not null;
    }

    public async Task UpdateAsync(User user)
    {
        await _rbac.UpdateUserProfileAsync(user.UserId, user.FullName, user.Email, user.Phone);
    }

    public async Task DeactivateAsync(User user)
    {
        await _rbac.DeactivateUserAsync(user.UserId);
    }

    public async Task<bool> ChangePasswordAsync(
        long userId,
        long tenantId,
        string currentPassword,
        string newPassword)
    {
        if (!PasswordPolicyValidator.IsValid(newPassword))
        {
            return false;
        }

        var user = await _userRepository.GetByIdAsync(userId, tenantId);
        if (user is null ||
            !user.IsActive ||
            !PasswordHasher.Verify(currentPassword, user.PasswordHash))
        {
            return false;
        }

        return await _userRepository.ChangePasswordAsync(
            userId,
            tenantId,
            user.PasswordHash,
            PasswordHasher.Hash(newPassword),
            DateTime.UtcNow);
    }

}