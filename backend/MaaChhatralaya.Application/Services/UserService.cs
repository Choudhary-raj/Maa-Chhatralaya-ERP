using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Security;
using MaaChhatralaya.Application.Validators;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class UserService : IUserService
{
    private const int MaxFailedLoginAttempts = 5;
    private static readonly TimeSpan LoginLockoutDuration =
        TimeSpan.FromMinutes(15);

    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISubscriptionService _subscriptionService;

    public UserService(
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        ISubscriptionService subscriptionService)
    {
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _subscriptionService = subscriptionService;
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
            () => _userRepository.AddAsync(user));
    }

public async Task<User?> LoginAsync(
    string username,
    string password)
{
    var user = await _userRepository
        .GetByUsernameAsync(username);

    if (user is null)
    {
        return null;
    }

    var isValidPassword =
        PasswordHasher.Verify(
            password,
            user.PasswordHash);

    if (!user.IsActive)
    {
        return null;
    }

    var nowUtc = DateTime.UtcNow;

    if (user.LockoutEndAtUtc > nowUtc)
    {
        return null;
    }

    if (!isValidPassword)
    {
        await _userRepository.RecordFailedLoginAsync(
            user.UserId,
            MaxFailedLoginAttempts,
            nowUtc,
            nowUtc.Add(LoginLockoutDuration));

        return null;
    }

    if (!await _userRepository.ResetLoginFailuresAsync(
            user.UserId,
            nowUtc))
    {
        return null;
    }

    return user;
}

    public async Task AssignRoleAsync(
        long userId,
        long roleId)
    {
        await _userRepository.AssignRoleAsync(
            userId,
            roleId);
    }

    public async Task<List<User>> GetAllAsync()
    {
        return await _userRepository.GetAllAsync();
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
        await _userRepository.UpdateAsync(user);
    }

    public async Task DeactivateAsync(User user)
    {
        await _userRepository.DeactivateAsync(user);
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