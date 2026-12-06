using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(
        long userId,
        long tenantId);

    Task<User?> GetByUsernameAsync(
        string username);

    Task AddAsync(User user);
}