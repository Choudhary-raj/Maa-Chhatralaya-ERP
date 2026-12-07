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

    Task AssignRoleAsync(
    long userId,
    long roleId);

Task<List<User>> GetAllAsync();
Task UpdateAsync(User user);

Task DeactivateAsync(User user);

}