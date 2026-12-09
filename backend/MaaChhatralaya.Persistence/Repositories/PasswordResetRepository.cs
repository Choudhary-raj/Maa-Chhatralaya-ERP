using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class PasswordResetRepository : IPasswordResetRepository
{
    private readonly HostelDbContext _context;

    public PasswordResetRepository(HostelDbContext context)
    {
        _context = context;
    }

    public async Task<User?> FindEligibleUserAsync(string usernameOrEmail)
    {
        var identifier = usernameOrEmail.Trim().ToLowerInvariant();
        var matches = await _context.Users
            .Where(user =>
                user.IsActive &&
                user.Email != null &&
                _context.Tenants.Any(tenant =>
                    tenant.TenantId == user.TenantId &&
                    tenant.IsActive) &&
                (user.Username.ToLower() == identifier ||
                 user.Email.ToLower() == identifier))
            .Take(2)
            .ToListAsync();

        return matches.Count == 1 ? matches[0] : null;
    }

    public async Task<bool> CreateTokenAsync(
        long userId,
        long tenantId,
        string tokenHash,
        DateTime createdAtUtc,
        DateTime expiresAtUtc)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var user = await LockUserAsync(userId, tenantId);
        var tenantIsActive = await _context.Tenants.AnyAsync(tenant =>
            tenant.TenantId == tenantId &&
            tenant.IsActive);

        if (user is null ||
            !user.IsActive ||
            string.IsNullOrWhiteSpace(user.Email) ||
            !tenantIsActive)
        {
            await transaction.RollbackAsync();
            return false;
        }

        await _context.PasswordResetTokens
            .Where(token =>
                token.UserId == userId &&
                token.TenantId == tenantId &&
                token.UsedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.UsedAtUtc, createdAtUtc));

        _context.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = userId,
            TenantId = tenantId,
            TokenHash = tokenHash,
            CreatedAtUtc = createdAtUtc,
            ExpiresAtUtc = expiresAtUtc
        });
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> ResetPasswordAsync(
        string tokenHash,
        string newPasswordHash,
        DateTime nowUtc)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var owner = await _context.PasswordResetTokens
            .AsNoTracking()
            .Where(token => token.TokenHash == tokenHash)
            .Select(token => new { token.UserId, token.TenantId })
            .SingleOrDefaultAsync();

        if (owner is null)
        {
            await transaction.RollbackAsync();
            return false;
        }

        var user = await LockUserAsync(owner.UserId, owner.TenantId);
        var tenantIsActive = await _context.Tenants.AnyAsync(tenant =>
            tenant.TenantId == owner.TenantId &&
            tenant.IsActive);
        var resetToken = await _context.PasswordResetTokens
            .FromSqlInterpolated(
                $"SELECT * FROM password_reset_tokens WHERE \"TokenHash\" = {tokenHash} FOR UPDATE")
            .SingleOrDefaultAsync();

        if (user is null ||
            !user.IsActive ||
            !tenantIsActive ||
            resetToken is null ||
            resetToken.UsedAtUtc is not null ||
            resetToken.ExpiresAtUtc <= nowUtc)
        {
            await transaction.RollbackAsync();
            return false;
        }

        var updatedCount = await _context.Users
            .Where(item =>
                item.UserId == owner.UserId &&
                item.TenantId == owner.TenantId &&
                item.IsActive)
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

        await _context.PasswordResetTokens
            .Where(token =>
                token.UserId == owner.UserId &&
                token.TenantId == owner.TenantId &&
                token.UsedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.UsedAtUtc, nowUtc));

        await _context.RefreshTokens
            .Where(token =>
                token.UserId == owner.UserId &&
                token.TenantId == owner.TenantId &&
                token.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.RevokedAtUtc, nowUtc));

        await _context.UserSessions
            .Where(session =>
                session.UserId == owner.UserId &&
                session.TenantId == owner.TenantId &&
                session.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(session => session.RevokedAtUtc, nowUtc));

        await transaction.CommitAsync();
        return true;
    }

    private Task<User?> LockUserAsync(long userId, long tenantId)
    {
        return _context.Users
            .FromSqlInterpolated(
                $"SELECT * FROM users WHERE \"UserId\" = {userId} AND \"TenantId\" = {tenantId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync();
    }
}
