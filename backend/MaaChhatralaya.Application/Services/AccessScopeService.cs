using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.AccessScopes;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

/// <summary>
/// Records which Hostel or Branch a user may work in. Nothing reads these scopes to allow or deny
/// access yet, so managing them never changes what any user can do.
/// </summary>
public sealed class AccessScopeService(
    IUserAccessScopeRepository scopes,
    IRbacAdministrationRepository accounts,
    IHostelRepository hostels,
    IBranchRepository branches,
    ISubscriptionRepository subscriptions,
    ICurrentUserService currentUser,
    IAuditLogService audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IAccessScopeService
{
    private const string AuditModule = "RBAC";

    public async Task<AccessScopeResponse> AssignAsync(AssignAccessScopeRequest request)
    {
        UserAccessScope? created = null;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // The lock that role changes and deactivations take, so the user's role and status
            // checked below cannot change before this commits.
            await LockTenantAsync();
            var actor = await RequireOwnerAsync();

            var target = await accounts.GetUserAsync(actor.TenantId, request.UserId!.Value)
                ?? throw new NotFoundException("User not found.");
            if (!target.IsActive)
            {
                throw new BusinessRuleException("An access scope can only be given to an active user.");
            }

            if (target.RoleId != request.RoleId)
            {
                throw new BusinessRuleException("An access scope must be for the user's current primary role.");
            }

            if (!CanHoldScope(target.Role, actor.TenantId))
            {
                throw new BusinessRuleException("This role cannot hold an access scope.");
            }

            if (request.HostelId is long hostelId)
            {
                // Row lock, as Hostel and Branch deactivation take: a competing deactivation either finishes first
                // (and is seen here) or waits until this assignment commits.
                var hostel = await hostels.GetByIdForUpdateAsync(hostelId, actor.TenantId)
                    ?? throw new NotFoundException("Hostel not found.");
                if (!hostel.IsActive)
                {
                    throw new BusinessRuleException("An access scope needs an active Hostel.");
                }
            }
            else
            {
                var branch = await branches.GetByIdForUpdateAsync(request.BranchId!.Value, actor.TenantId)
                    ?? throw new NotFoundException("Branch not found.");
                if (!branch.IsActive)
                {
                    throw new BusinessRuleException("An access scope needs an active Branch.");
                }
            }

            var scope = new UserAccessScope
            {
                TenantId = actor.TenantId,
                UserId = target.UserId,
                RoleId = target.RoleId,
                HostelId = request.HostelId,
                BranchId = request.BranchId,
                GrantedByUserId = actor.UserId,
                GrantedAtUtc = clock.GetUtcNow().UtcDateTime
            };
            await scopes.AddAsync(scope);
            await scopes.SaveChangesAsync();

            await audit.LogAsync(AuditModule, "AssignAccessScope", "UserAccessScope", scope.UserAccessScopeId,
                JsonSerializer.Serialize(new
                {
                    scope.UserId, scope.RoleId, scope.HostelId, scope.BranchId, scope.GrantedByUserId
                }));
            created = scope;
        });
        return ToResponse(created!);
    }

    public async Task<AccessScopeResponse> RevokeAsync(long scopeId)
    {
        UserAccessScope? revoked = null;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var actor = await RequireOwnerAsync();
            var scope = await scopes.GetByIdAsync(actor.TenantId, scopeId)
                ?? throw new NotFoundException("Access scope not found.");
            if (scope.RevokedAtUtc is not null)
            {
                throw new BusinessRuleException(IUserAccessScopeRepository.AlreadyRevokedMessage);
            }

            // The row is kept: only the two revocation columns are written.
            scope.RevokedByUserId = actor.UserId;
            // Never earlier than the grant: this instance's clock may lag the one that recorded it, and
            // the database check requires RevokedAtUtc >= GrantedAtUtc.
            var now = clock.GetUtcNow().UtcDateTime;
            scope.RevokedAtUtc = now < scope.GrantedAtUtc ? scope.GrantedAtUtc : now;
            await scopes.SaveChangesAsync();

            await audit.LogAsync(AuditModule, "RevokeAccessScope", "UserAccessScope", scope.UserAccessScopeId,
                JsonSerializer.Serialize(new
                {
                    scope.UserId, scope.RoleId, scope.HostelId, scope.BranchId,
                    scope.GrantedByUserId, scope.GrantedAtUtc, scope.RevokedByUserId
                }));
            revoked = scope;
        });
        return ToResponse(revoked!);
    }

    public async Task<List<AccessScopeResponse>> ListAsync(long? userId, bool includeRevoked)
    {
        var actor = await RequireOwnerAsync();
        return (await scopes.ListAsync(actor.TenantId, userId, includeRevoked)).Select(ToResponse).ToList();
    }

    public async Task<AccessScopeReadiness> GetReadinessAsync()
    {
        var actor = await RequireOwnerAsync();
        var active = await scopes.ListAsync(actor.TenantId, null, includeRevoked: false);

        // A user is unmapped unless an active scope exists for the role they hold now.
        var unscoped = (await scopes.GetScopeEligibleUsersAsync(actor.TenantId))
            .Where(user => !active.Any(scope => scope.UserId == user.UserId && scope.RoleId == user.RoleId))
            .Select(user => new UnscopedUser(
                user.UserId, user.Username, user.FullName, user.RoleId, user.Role!.RoleCode))
            .ToList();

        var users = (await scopes.GetUsersAsync(actor.TenantId, active.Select(scope => scope.UserId).Distinct().ToList()))
            .ToDictionary(user => user.UserId);
        var hostelsById = (await hostels.GetAllAsync(actor.TenantId)).ToDictionary(hostel => hostel.HostelId);
        var branchesById = (await branches.GetAllAsync(actor.TenantId)).ToDictionary(branch => branch.BranchId);
        var stale = new List<StaleAccessScope>();
        foreach (var scope in active)
        {
            var reasons = new List<string>();
            if (!users.TryGetValue(scope.UserId, out var user) || !user.IsActive)
            {
                reasons.Add("UserInactive");
            }
            else if (user.RoleId != scope.RoleId)
            {
                reasons.Add("PrimaryRoleChanged");
            }

            if (scope.HostelId is long hostelId &&
                (!hostelsById.TryGetValue(hostelId, out var hostel) || !hostel.IsActive))
            {
                reasons.Add("HostelInactive");
            }

            if (scope.BranchId is long branchId &&
                (!branchesById.TryGetValue(branchId, out var branch) || !branch.IsActive))
            {
                reasons.Add("BranchInactive");
            }

            if (reasons.Count > 0)
            {
                stale.Add(new StaleAccessScope(ToResponse(scope), reasons));
            }
        }

        return new AccessScopeReadiness(ScopesEnforced: false, unscoped, stale);
    }

    // Shared WARDEN and ACCOUNTANT, or the tenant's own custom roles. ADMIN, SUPER_ADMIN, STUDENT and
    // every other shared role are excluded, and the database trigger enforces the same rule.
    private static bool CanHoldScope(SystemRole? role, long tenantId) =>
        role is { TenantId: null, IsSystemRole: true, RoleCode: "WARDEN" or "ACCOUNTANT" } ||
        (role is { IsSystemRole: false } && role.TenantId == tenantId);

    private async Task LockTenantAsync()
    {
        if (currentUser.TenantId <= 0 || !await subscriptions.LockTenantAsync(currentUser.TenantId))
        {
            throw new ForbiddenException("A valid tenant is required.");
        }
    }

    // Delegation stays with the built-in owner roles; no grantable permission can confer it.
    private async Task<User> RequireOwnerAsync()
    {
        var actor = await accounts.GetUserAsync(currentUser.TenantId, currentUser.UserId);
        if (actor is not { IsActive: true } || actor.RoleId != currentUser.RoleId ||
            actor.Role is not { TenantId: null, IsSystemRole: true, RoleCode: "ADMIN" or "SUPER_ADMIN" })
        {
            throw new ForbiddenException("Only an ADMIN or SUPER_ADMIN can manage access scopes.");
        }

        return actor;
    }

    private static AccessScopeResponse ToResponse(UserAccessScope scope) => new(
        scope.UserAccessScopeId, scope.UserId, scope.RoleId, scope.HostelId, scope.BranchId,
        scope.GrantedByUserId, scope.GrantedAtUtc, scope.RevokedByUserId, scope.RevokedAtUtc);
}
