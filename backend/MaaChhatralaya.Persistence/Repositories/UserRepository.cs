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

    public async Task<User?> GetByUsernameAsync(
        string username)
    {
        return await _context.Users
            .Include(x => x.Role)
            .FirstOrDefaultAsync(
                x => x.Username == username);
    }

    public async Task RecordFailedLoginAsync(
        long userId,
        int maxFailedAttempts,
        DateTime nowUtc,
        DateTime lockoutEndAtUtc)
    {
        await _context.Users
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
    var user = await _context.Users
        .FirstOrDefaultAsync(
            x => x.UserId == userId);

    if (user is null)
{
    throw new Exception(
        "User not found");
}

    user.RoleId = roleId;

    await _context.SaveChangesAsync();
}

public async Task<List<User>> GetAllAsync()
{
    return await _context.Users
        .OrderBy(x => x.UserId)
        .ToListAsync();
}

public async Task UpdateAsync(User user)
{
    _context.Users.Update(user);

    await _context.SaveChangesAsync();
}

public async Task DeactivateAsync(User user)
{
    user.IsActive = false;

    _context.Users.Update(user);

    await _context.SaveChangesAsync();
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