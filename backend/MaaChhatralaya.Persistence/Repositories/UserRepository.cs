using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly HostelDbContext _context;

    public UserRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(
    long userId,
    long tenantId)
{
    return await _context.Users
        .Include(user => user.Role)
        .FirstOrDefaultAsync(
            x =>
                x.UserId == userId &&
                x.TenantId == tenantId);
}

    public Task<long?> GetFirstActiveAdminIdAsync(long tenantId)
    {
        return _context.Users
            .Where(user =>
                user.TenantId == tenantId &&
                user.IsActive &&
                user.Role != null &&
                user.Role.RoleCode == "ADMIN" &&
                (user.Role.TenantId == null || user.Role.TenantId == tenantId))
            .OrderBy(user => user.UserId)
            .Select(user => (long?)user.UserId)
            .FirstOrDefaultAsync();
    }

    public async Task<User?> GetByUsernameAsync(
        string username)
    {
        return await _context.Users
            .Include(x => x.Role)
            .FirstOrDefaultAsync(
                x => x.Username == username);
    }

    public async Task<bool> RecordFailedLoginAsync(
        long userId,
        int maxFailedAttempts,
        DateTime nowUtc,
        DateTime lockoutEndAtUtc)
    {
        var updatedCount = await _context.Users
            .Where(user =>
                user.UserId == userId &&
                (user.LockoutEndAtUtc == null ||
                 user.LockoutEndAtUtc <= nowUtc))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    user => user.AccessFailedCount,
                    user =>
                        user.LockoutEndAtUtc != null &&
                        user.LockoutEndAtUtc <= nowUtc
                            ? 1
                            : user.AccessFailedCount + 1)
                .SetProperty(
                    user => user.LockoutEndAtUtc,
                    user =>
                        user.LockoutEndAtUtc != null &&
                        user.LockoutEndAtUtc <= nowUtc
                            ? maxFailedAttempts == 1
                                ? (DateTime?)lockoutEndAtUtc
                                : null
                            : user.AccessFailedCount + 1 >=
                              maxFailedAttempts
                                ? lockoutEndAtUtc
                                : user.LockoutEndAtUtc));

        // Rows already locked are excluded by the filter above, so an updated row that is
        // now locked was locked by this failure.
        return updatedCount > 0 &&
               await _context.Users
                   .AsNoTracking()
                   .AnyAsync(user =>
                       user.UserId == userId &&
                       user.LockoutEndAtUtc > nowUtc);
    }

    public async Task<bool> ResetLoginFailuresAsync(
        long userId,
        DateTime nowUtc)
    {
        var updatedCount = await _context.Users
            .Where(user =>
                user.UserId == userId &&
                (user.LockoutEndAtUtc == null ||
                 user.LockoutEndAtUtc <= nowUtc))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    user => user.AccessFailedCount,
                    0)
                .SetProperty(
                    user => user.LockoutEndAtUtc,
                    (DateTime?)null));

        return updatedCount > 0;
    }

    public async Task AddAsync(User user)
    {
        await _context.Users.AddAsync(user);

        await _context.SaveChangesAsync();
    }

    public async Task AssignRoleAsync(
    long userId,
    long roleId)
{
    await using var transaction =
        await _context.Database.BeginTransactionAsync();

    var user = await _context.Users
        .FromSqlInterpolated(
            $"SELECT * FROM users WHERE \"UserId\" = {userId} FOR UPDATE")
        .AsNoTracking()
        .SingleOrDefaultAsync();

    if (user is null)
    {
        throw new Exception(
            "User not found");
    }

    await AssignRoleInTransactionAsync(user.UserId, user.TenantId, roleId);
    await transaction.CommitAsync();
 }

 public async Task AssignRoleInTransactionAsync(long userId, long tenantId, long roleId)
 {
    var user = await _context.Users
        .FromSqlInterpolated(
            $"SELECT * FROM users WHERE \"UserId\" = {userId} AND \"TenantId\" = {tenantId} FOR UPDATE")
        .AsNoTracking()
        .SingleOrDefaultAsync();
    if (user is null)
    {
        throw new InvalidOperationException("User no longer exists.");
    }

    if (user.RoleId == roleId)
    {
        return;
    }

    var nowUtc = DateTime.UtcNow;
    await _context.Users
        .Where(item =>
            item.UserId == user.UserId &&
            item.TenantId == user.TenantId)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(item => item.RoleId, roleId));

    await _context.RefreshTokens
        .Where(token =>
            token.UserId == user.UserId &&
            token.TenantId == user.TenantId &&
            token.RevokedAtUtc == null)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(token => token.RevokedAtUtc, nowUtc));

    await _context.UserSessions
        .Where(session =>
            session.UserId == user.UserId &&
            session.TenantId == user.TenantId &&
            session.RevokedAtUtc == null)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(session => session.RevokedAtUtc, nowUtc));

}

public async Task<List<User>> GetAllAsync(long tenantId)
{
    return await _context.Users
        .Where(user => user.TenantId == tenantId)
        .OrderBy(x => x.UserId)
        .ToListAsync();
}

public async Task UpdateAsync(User user)
{
    var updatedCount = await _context.Users
        .Where(item =>
            item.UserId == user.UserId &&
            item.TenantId == user.TenantId)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(item => item.FullName, user.FullName)
            .SetProperty(item => item.Email, user.Email)
            .SetProperty(item => item.Phone, user.Phone));

    if (updatedCount == 0)
    {
        throw new DbUpdateConcurrencyException("User no longer exists.");
    }
}

public async Task DeactivateAsync(User user)
{
    user.IsActive = false;

    var updatedCount = await _context.Users
        .Where(item =>
            item.UserId == user.UserId &&
            item.TenantId == user.TenantId)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(item => item.IsActive, false));

    if (updatedCount == 0)
    {
        throw new DbUpdateConcurrencyException("User no longer exists.");
    }
}

public async Task<bool> ChangePasswordAsync(
    long userId,
    long tenantId,
    string expectedPasswordHash,
    string newPasswordHash,
    DateTime nowUtc)
{
    await using var transaction =
        await _context.Database.BeginTransactionAsync();

    var user = await _context.Users
        .FromSqlInterpolated(
            $"SELECT * FROM users WHERE \"UserId\" = {userId} AND \"TenantId\" = {tenantId} FOR UPDATE")
        .AsNoTracking()
        .SingleOrDefaultAsync();

    if (user is null ||
        !user.IsActive ||
        user.PasswordHash != expectedPasswordHash)
    {
        await transaction.RollbackAsync();
        return false;
    }

    var updatedCount = await _context.Users
        .Where(item =>
            item.UserId == userId &&
            item.TenantId == tenantId &&
            item.IsActive &&
            item.PasswordHash == expectedPasswordHash)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(item => item.PasswordHash, newPasswordHash)
            .SetProperty(item => item.AccessFailedCount, 0)
            .SetProperty(item => item.LockoutEndAtUtc, (DateTime?)null)
            .SetProperty(item => item.LastPasswordChangeUtc, nowUtc));

    if (updatedCount == 0)
    {
        await transaction.RollbackAsync();
        return false;
    }

    await _context.RefreshTokens
        .Where(token =>
            token.UserId == userId &&
            token.TenantId == tenantId &&
            token.RevokedAtUtc == null)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(token => token.RevokedAtUtc, nowUtc));

    await _context.PasswordResetTokens
        .Where(token =>
            token.UserId == userId &&
            token.TenantId == tenantId &&
            token.UsedAtUtc == null)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(token => token.UsedAtUtc, nowUtc));

    await _context.UserSessions
        .Where(session =>
            session.UserId == userId &&
            session.TenantId == tenantId &&
            session.RevokedAtUtc == null)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(session => session.RevokedAtUtc, nowUtc));

    await transaction.CommitAsync();
    return true;
}
}