using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(
        long userId,
        long tenantId);

    Task<User?> GetByUsernameAsync(
        string username);

    Task RecordFailedLoginAsync(
        long userId,
        int maxFailedAttempts,
        DateTime nowUtc,
        DateTime lockoutEndAtUtc);

    Task<bool> ResetLoginFailuresAsync(
        long userId,
        DateTime nowUtc);

    Task AddAsync(User user);

    Task AssignRoleAsync(
    long userId,
    long roleId);

Task<List<User>> GetAllAsync();
Task UpdateAsync(User user);

Task DeactivateAsync(User user);

Task<bool> ChangePasswordAsync(
    long userId,
    long tenantId,
    string expectedPasswordHash,
    string newPasswordHash,
    DateTime nowUtc);

}