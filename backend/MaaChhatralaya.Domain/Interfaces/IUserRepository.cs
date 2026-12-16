using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(
        long userId,
        long tenantId);

    Task<long?> GetFirstActiveAdminIdAsync(long tenantId);

    Task<User?> GetByUsernameAsync(
        string username);

    // Returns true when this failure locked the account.
    Task<bool> RecordFailedLoginAsync(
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

    Task AssignRoleInTransactionAsync(long userId, long tenantId, long roleId);

Task<List<User>> GetAllAsync(long tenantId);
Task UpdateAsync(User user);

Task DeactivateAsync(User user);

Task<bool> ChangePasswordAsync(
    long userId,
    long tenantId,
    string expectedPasswordHash,
    string newPasswordHash,
    DateTime nowUtc);

}