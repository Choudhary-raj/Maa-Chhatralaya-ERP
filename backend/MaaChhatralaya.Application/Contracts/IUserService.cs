using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Application.Security;

namespace MaaChhatralaya.Application.Contracts;

public interface IUserService
{
    Task<User?> GetByIdAsync(long userId);

    Task<User?> GetByUsernameAsync(string username);

    Task CreateAsync(User user);
    Task CreateManagedAsync(User user);

    Task<User?> LoginAsync(
        string username,
        string password);

    Task AssignRoleAsync(
        long userId,
        long roleId);
    
    Task<List<User>> GetAllAsync();
    Task<bool> UsernameExistsAsync(
    string username);
    Task UpdateAsync(User user);
    Task DeactivateAsync(User user);

    Task<bool> ChangePasswordAsync(
        long userId,
        long tenantId,
        string currentPassword,
        string newPassword);
}