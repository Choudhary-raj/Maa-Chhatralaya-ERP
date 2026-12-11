using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IPasswordResetRepository
{
    Task<User?> FindEligibleUserAsync(string usernameOrEmail);

    Task<bool> CreateTokenAsync(
        long userId,
        long tenantId,
        string tokenHash,
        DateTime createdAtUtc,
        DateTime expiresAtUtc);

    Task<bool> ResetPasswordAsync(
        string tokenHash,
        string newPasswordHash,
        DateTime nowUtc);
}
