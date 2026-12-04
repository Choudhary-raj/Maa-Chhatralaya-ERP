using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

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
        await _userRepository
            .AddAsync(user);
    }
}