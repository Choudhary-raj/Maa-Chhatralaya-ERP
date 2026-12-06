using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Security;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;

    private readonly ICurrentUserService _currentUserService;

    public UserService(
        IUserRepository userRepository,
        ICurrentUserService currentUserService)
    {
        _userRepository = userRepository;
        _currentUserService = currentUserService;
    }

    public async Task<User?> GetByIdAsync(long userId)
    {
        var tenantId =
            _currentUserService.TenantId;

        return await _userRepository
            .GetByIdAsync(
                userId,
                tenantId);
    }

    public async Task<User?> GetByUsernameAsync(
        string username)
    {
        return await _userRepository
            .GetByUsernameAsync(username);
    }

    public async Task CreateAsync(User user)
    {
        user.PasswordHash =
            PasswordHasher.Hash(
                user.PasswordHash);

        await _userRepository
            .AddAsync(user);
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

        if (!isValidPassword)
        {
            return null;
        }

        return user;
    }
}