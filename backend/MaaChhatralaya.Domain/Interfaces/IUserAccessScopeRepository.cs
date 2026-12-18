using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IUserAccessScopeRepository
{
    const string DuplicateMessage = "The user already holds this access scope.";
    const string AlreadyRevokedMessage = "The access scope has already been revoked.";

    Task AddAsync(UserAccessScope scope);

    /// <summary>A tracked row, so that a revocation can be recorded on it.</summary>
    Task<UserAccessScope?> GetByIdAsync(long tenantId, long scopeId);

    Task<List<UserAccessScope>> ListAsync(long tenantId, long? userId, bool includeRevoked);

    /// <summary>
    /// Active users of the tenant whose primary role can hold a scope: the shared WARDEN and
    /// ACCOUNTANT roles and the tenant's own custom roles.
    /// </summary>
    Task<List<User>> GetScopeEligibleUsersAsync(long tenantId);

    Task<List<User>> GetUsersAsync(long tenantId, IReadOnlyCollection<long> userIds);

    /// <summary>Saves; a duplicate active scope or a second revocation becomes a business-rule conflict.</summary>
    Task SaveChangesAsync();
}
