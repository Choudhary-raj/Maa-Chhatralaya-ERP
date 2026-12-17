using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly HostelDbContext _context;

    public RefreshTokenRepository(HostelDbContext context)
    {
        _context = context;
    }

    public async Task<long?> AddAsync(
        RefreshToken refreshToken,
        UserSession userSession,
        long expectedRoleId)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var user = await LockUserAsync(
            refreshToken.UserId,
            refreshToken.TenantId);

        if (user is null || !user.IsActive || user.RoleId != expectedRoleId)
        {
            await transaction.RollbackAsync();
            return null;
        }

        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync();

        userSession.RefreshTokenId = refreshToken.RefreshTokenId;
        _context.UserSessions.Add(userSession);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return userSession.UserSessionId;
    }

    public Task<RefreshToken?> FindByTokenHashAsync(string tokenHash)
    {
        return _context.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash);
    }

    public Task<DateTime?> GetFamilyCreatedAtUtcAsync(Guid familyId)
    {
        return _context.RefreshTokens
            .Where(token => token.FamilyId == familyId)
            .MinAsync(token => (DateTime?)token.CreatedAtUtc);
    }

    public async Task<bool> TryRotateAsync(
        string tokenHash,
        RefreshToken replacement,
        DateTime nowUtc)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var owner = await _context.RefreshTokens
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

        var current = await _context.RefreshTokens
            .FromSqlInterpolated(
                $"SELECT * FROM refresh_tokens WHERE \"TokenHash\" = {tokenHash} FOR UPDATE")
            .SingleOrDefaultAsync();

        if (current is null)
        {
            await transaction.RollbackAsync();
            return false;
        }

        var session = await _context.UserSessions
            .FromSqlInterpolated(
                $"SELECT * FROM user_sessions WHERE \"RefreshTokenId\" = {current.RefreshTokenId} AND \"RevokedAtUtc\" IS NULL FOR UPDATE")
            .SingleOrDefaultAsync();

        if (user is null ||
            !user.IsActive ||
            current.RevokedAtUtc is not null ||
            current.ExpiresAtUtc <= nowUtc ||
            session is null)
        {
            await RevokeActiveFamilyAsync(current.FamilyId, nowUtc);
            await transaction.CommitAsync();
            return false;
        }

        _context.RefreshTokens.Add(replacement);
        await _context.SaveChangesAsync();

        current.RevokedAtUtc = nowUtc;
        current.ReplacedByRefreshTokenId =
            replacement.RefreshTokenId;
        session.RefreshTokenId = replacement.RefreshTokenId;
        session.LastSeenAtUtc = nowUtc;
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();
        return true;
    }

    public async Task<UserSession?> RevokeAsync(
        string tokenHash,
        DateTime nowUtc)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var token = await _context.RefreshTokens
            .AsNoTracking()
            .Where(item => item.TokenHash == tokenHash)
            .Select(item => new
            {
                item.RefreshTokenId,
                item.UserId,
                item.TenantId
            })
            .SingleOrDefaultAsync();

        if (token is null)
        {
            await transaction.RollbackAsync();
            return null;
        }

        var user = await LockUserAsync(token.UserId, token.TenantId);
        if (user is null)
        {
            await transaction.RollbackAsync();
            return null;
        }

        var session = await _context.UserSessions
            .FromSqlInterpolated(
                $"SELECT * FROM user_sessions WHERE \"RefreshTokenId\" = {token.RefreshTokenId} AND \"UserId\" = {token.UserId} AND \"TenantId\" = {token.TenantId} AND \"RevokedAtUtc\" IS NULL FOR UPDATE")
            .SingleOrDefaultAsync();
        if (session is null)
        {
            await transaction.RollbackAsync();
            return null;
        }

        var updatedCount = await _context.RefreshTokens
            .Where(item =>
                item.RefreshTokenId == token.RefreshTokenId &&
                item.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.RevokedAtUtc, nowUtc));

        if (updatedCount == 0)
        {
            await transaction.RollbackAsync();
            return null;
        }

        session.RevokedAtUtc = nowUtc;
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return session;
    }

    public async Task RevokeFamilyAsync(
        Guid familyId,
        DateTime nowUtc)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var owner = await _context.RefreshTokens
            .AsNoTracking()
            .Where(item => item.FamilyId == familyId)
            .Select(item => new { item.UserId, item.TenantId })
            .FirstOrDefaultAsync();

        if (owner is null)
        {
            await transaction.RollbackAsync();
            return;
        }

        var user = await LockUserAsync(owner.UserId, owner.TenantId);
        if (user is null)
        {
            await transaction.RollbackAsync();
            return;
        }

        await RevokeActiveFamilyAsync(familyId, nowUtc);
        await transaction.CommitAsync();
    }

    public async Task RevokeAllForUserAsync(
        long userId,
        long tenantId,
        DateTime nowUtc)
    {
        // Joins the caller's transaction when there is one, so the revocation commits with it.
        await using var transaction = _context.Database.CurrentTransaction is null
            ? await _context.Database.BeginTransactionAsync()
            : null;

        var user = await LockUserAsync(userId, tenantId);
        if (user is null)
        {
            return;
        }

        await _context.RefreshTokens
            .Where(token =>
                token.UserId == userId &&
                token.TenantId == tenantId &&
                token.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.RevokedAtUtc, nowUtc));

        await _context.UserSessions
            .Where(session =>
                session.UserId == userId &&
                session.TenantId == tenantId &&
                session.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(session => session.RevokedAtUtc, nowUtc));

        if (transaction is not null)
        {
            await transaction.CommitAsync();
        }
    }

    public Task<long?> GetActiveSessionIdForRefreshTokenAsync(
        long refreshTokenId)
    {
        return _context.UserSessions
            .Where(session =>
                session.RefreshTokenId == refreshTokenId &&
                session.RevokedAtUtc == null)
            .Select(session => (long?)session.UserSessionId)
            .SingleOrDefaultAsync();
    }

    public Task<List<UserSession>> GetActiveSessionsAsync(
        long userId,
        long tenantId,
        DateTime nowUtc)
    {
        return QueryActiveSessions(userId, tenantId, nowUtc)
            .OrderByDescending(session => session.LastSeenAtUtc)
            .ToListAsync();
    }

    public Task<int> GetActiveSessionCountAsync(
        long userId,
        long tenantId,
        DateTime nowUtc)
    {
        return QueryActiveSessions(userId, tenantId, nowUtc)
            .CountAsync();
    }

    public async Task<bool> IsActiveSessionAsync(
        long userId,
        long tenantId,
        long userSessionId,
        DateTime nowUtc)
    {
        var active = await QueryActiveSessions(userId, tenantId, nowUtc)
            .AnyAsync(session => session.UserSessionId == userSessionId);
        if (!active)
        {
            return false;
        }

        await _context.UserSessions
            .Where(session =>
                session.UserSessionId == userSessionId &&
                session.UserId == userId &&
                session.TenantId == tenantId &&
                session.RevokedAtUtc == null &&
                session.LastSeenAtUtc <= nowUtc.AddMinutes(-5))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(session => session.LastSeenAtUtc, nowUtc));

        return true;
    }

    public async Task<bool> RevokeSessionAsync(
        long userId,
        long tenantId,
        long userSessionId,
        DateTime nowUtc)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var user = await LockUserAsync(userId, tenantId);
        if (user is null)
        {
            await transaction.RollbackAsync();
            return false;
        }

        var session = await _context.UserSessions
            .FromSqlInterpolated(
                $"SELECT * FROM user_sessions WHERE \"UserSessionId\" = {userSessionId} AND \"UserId\" = {userId} AND \"TenantId\" = {tenantId} AND \"RevokedAtUtc\" IS NULL FOR UPDATE")
            .SingleOrDefaultAsync();
        if (session is null)
        {
            await transaction.RollbackAsync();
            return false;
        }

        var familyId = await _context.RefreshTokens
            .Where(token =>
                token.RefreshTokenId == session.RefreshTokenId &&
                token.UserId == userId &&
                token.TenantId == tenantId)
            .Select(token => (Guid?)token.FamilyId)
            .SingleOrDefaultAsync();
        if (familyId is null)
        {
            await transaction.RollbackAsync();
            return false;
        }

        await RevokeActiveFamilyAsync(familyId.Value, nowUtc);
        await transaction.CommitAsync();
        return true;
    }

    public async Task<int?> RevokeAllExceptSessionAsync(
        long userId,
        long tenantId,
        long currentSessionId,
        DateTime nowUtc)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var user = await LockUserAsync(userId, tenantId);
        if (user is null)
        {
            await transaction.RollbackAsync();
            return null;
        }

        var currentSession = await _context.UserSessions
            .FromSqlInterpolated(
                $"SELECT * FROM user_sessions WHERE \"UserSessionId\" = {currentSessionId} AND \"UserId\" = {userId} AND \"TenantId\" = {tenantId} AND \"RevokedAtUtc\" IS NULL FOR UPDATE")
            .SingleOrDefaultAsync();
        if (currentSession is null)
        {
            await transaction.RollbackAsync();
            return null;
        }

        var currentFamilyId = await _context.RefreshTokens
            .Where(token =>
                token.RefreshTokenId == currentSession.RefreshTokenId &&
                token.UserId == userId &&
                token.TenantId == tenantId &&
                token.RevokedAtUtc == null &&
                token.ExpiresAtUtc > nowUtc)
            .Select(token => (Guid?)token.FamilyId)
            .SingleOrDefaultAsync();
        if (currentFamilyId is null)
        {
            await transaction.RollbackAsync();
            return null;
        }

        await _context.RefreshTokens
            .Where(token =>
                token.UserId == userId &&
                token.TenantId == tenantId &&
                token.FamilyId != currentFamilyId.Value &&
                token.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.RevokedAtUtc, nowUtc));

        var revokedSessionCount = await _context.UserSessions
            .Where(session =>
                session.UserId == userId &&
                session.TenantId == tenantId &&
                session.UserSessionId != currentSessionId &&
                session.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(session => session.RevokedAtUtc, nowUtc));

        await transaction.CommitAsync();
        return revokedSessionCount;
    }

    private Task<User?> LockUserAsync(long userId, long tenantId)
    {
        return _context.Users
            .FromSqlInterpolated(
                $"SELECT * FROM users WHERE \"UserId\" = {userId} AND \"TenantId\" = {tenantId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync();
    }

    private IQueryable<UserSession> QueryActiveSessions(
        long userId,
        long tenantId,
        DateTime nowUtc)
    {
        return _context.UserSessions
            .Where(session =>
                session.UserId == userId &&
                session.TenantId == tenantId &&
                session.RevokedAtUtc == null &&
                _context.Users.Any(user =>
                    user.UserId == session.UserId &&
                    user.TenantId == session.TenantId &&
                    user.IsActive) &&
                _context.Tenants.Any(tenant =>
                    tenant.TenantId == session.TenantId &&
                    tenant.IsActive))
            .Join(
                _context.RefreshTokens.Where(token =>
                    token.RevokedAtUtc == null &&
                    token.ExpiresAtUtc > nowUtc),
                session => session.RefreshTokenId,
                token => token.RefreshTokenId,
                (session, _) => session);
    }

    private async Task<int> RevokeActiveFamilyAsync(
        Guid familyId,
        DateTime nowUtc)
    {
        var updatedCount = await _context.RefreshTokens
            .Where(token =>
                token.FamilyId == familyId &&
                token.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(token => token.RevokedAtUtc, nowUtc));

        await _context.UserSessions
            .Where(session =>
                session.RevokedAtUtc == null &&
                _context.RefreshTokens.Any(token =>
                    token.RefreshTokenId == session.RefreshTokenId &&
                    token.FamilyId == familyId))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(session => session.RevokedAtUtc, nowUtc));

        return updatedCount;
    }
}
