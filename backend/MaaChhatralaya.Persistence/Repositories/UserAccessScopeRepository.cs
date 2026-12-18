using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Configurations;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class UserAccessScopeRepository(HostelDbContext context) : IUserAccessScopeRepository
{
    public async Task AddAsync(UserAccessScope scope) => await context.UserAccessScopes.AddAsync(scope);

    public Task<UserAccessScope?> GetByIdAsync(long tenantId, long scopeId) =>
        context.UserAccessScopes.SingleOrDefaultAsync(
            item => item.UserAccessScopeId == scopeId && item.TenantId == tenantId);

    public Task<List<UserAccessScope>> ListAsync(long tenantId, long? userId, bool includeRevoked) =>
        context.UserAccessScopes.AsNoTracking()
            .Where(item => item.TenantId == tenantId &&
                (userId == null || item.UserId == userId) &&
                (includeRevoked || item.RevokedAtUtc == null))
            .OrderBy(item => item.UserAccessScopeId)
            .ToListAsync();

    public Task<List<User>> GetScopeEligibleUsersAsync(long tenantId) =>
        context.Users.AsNoTracking().Include(item => item.Role)
            .Where(item => item.TenantId == tenantId && item.IsActive && item.Role != null &&
                ((item.Role.TenantId == null && item.Role.IsSystemRole &&
                    (item.Role.RoleCode == "WARDEN" || item.Role.RoleCode == "ACCOUNTANT")) ||
                 (item.Role.TenantId == tenantId && !item.Role.IsSystemRole)))
            .OrderBy(item => item.UserId)
            .ToListAsync();

    public Task<List<User>> GetUsersAsync(long tenantId, IReadOnlyCollection<long> userIds) =>
        context.Users.AsNoTracking()
            .Where(item => item.TenantId == tenantId && userIds.Contains(item.UserId))
            .ToListAsync();

    public async Task SaveChangesAsync()
    {
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: UserAccessScopeConfiguration.ActiveHostelIndex
                    or UserAccessScopeConfiguration.ActiveBranchIndex
            })
        {
            // A concurrent request granted the same scope first.
            throw new BusinessRuleException(IUserAccessScopeRepository.DuplicateMessage);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.RestrictViolation })
        {
            // The history trigger: a concurrent request revoked the scope first.
            throw new BusinessRuleException(IUserAccessScopeRepository.AlreadyRevokedMessage);
        }
    }
}
