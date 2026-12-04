using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IUserService
{
    Task<User?> GetByIdAsync(long userId);

    Task<User?> GetByUsernameAsync(string username);

    Task CreateAsync(User user);
}