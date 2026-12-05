using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Application.Security;

namespace MaaChhatralaya.Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;

    public UserService(
        IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<User?> GetByIdAsync(long userId)
    {
        return await _userRepository
            .GetByIdAsync(userId);
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        return await _userRepository
            .GetByUsernameAsync(username);
    }

    public async Task CreateAsync(User user)
{
    user.PasswordHash =
        PasswordHasher.Hash(user.PasswordHash);

    await _userRepository.AddAsync(user);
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