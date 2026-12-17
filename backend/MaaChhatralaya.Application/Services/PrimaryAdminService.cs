using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Tenants;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

/// <summary>
/// Platform operation: the callers are gated to SUPER_ADMIN at the controller and may act on any
/// tenant, so every read and write here names the target tenant.
/// </summary>
public sealed class PrimaryAdminService(
    ITenantRepository tenants,
    IRbacAdministrationRepository users,
    IRefreshTokenRepository refreshTokens,
    ICurrentUserService currentUser,
    IAuditLogService audit,
    IUnitOfWork unitOfWork) : IPrimaryAdminService
{
    public async Task<PrimaryAdminResponse> GetAsync(long tenantId)
    {
        if (await tenants.GetByIdAsync(tenantId) is null)
        {
            throw new NotFoundException("Tenant not found.");
        }

        return new PrimaryAdminResponse(tenantId, await tenants.GetPrimaryAdminUserIdAsync(tenantId));
    }

    public async Task<List<PrimaryAdminHistoryEntry>> GetHistoryAsync(long tenantId)
    {
        if (await tenants.GetByIdAsync(tenantId) is null)
        {
            throw new NotFoundException("Tenant not found.");
        }

        return (await tenants.GetPrimaryAdminAuditAsync(tenantId))
            .Select(log =>
            {
                var change = JsonSerializer.Deserialize<Change>(log.Description)!;
                return new PrimaryAdminHistoryEntry(
                    log.ActionName, log.UserId, change.Before, change.After, change.Reason, log.CreatedAt);
            })
            .ToList();
    }

    public async Task<PrimaryAdminResponse> SetAsync(long tenantId, SetPrimaryAdminRequest request)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Conflicts with the lock that role changes and deactivations take on the tenant.
            if (!await tenants.LockForPrimaryAdminAsync(tenantId))
            {
                throw new NotFoundException("Tenant not found.");
            }

            var previous = await tenants.GetPrimaryAdminUserIdAsync(tenantId);
            if (previous != request.ExpectedPrimaryAdminUserId)
            {
                throw new BusinessRuleException(
                    "The Primary ADMIN has changed since it was read. Reload it and try again.");
            }

            var target = await users.GetUserAsync(tenantId, request.UserId)
                ?? throw new NotFoundException("User not found.");
            if (!target.IsActive ||
                target.Role is not { TenantId: null, IsSystemRole: true, RoleCode: "ADMIN" })
            {
                throw new BusinessRuleException("The Primary ADMIN must be an active ADMIN of the tenant.");
            }

            if (previous == target.UserId)
            {
                return;
            }

            var now = DateTime.UtcNow;
            await tenants.SetPrimaryAdminUserIdAsync(tenantId, target.UserId, now);
            if (previous is long previousUserId)
            {
                await refreshTokens.RevokeAllForUserAsync(previousUserId, tenantId, now);
            }

            await audit.LogForUserAsync(currentUser.UserId, tenantId, "Tenant",
                previous is null ? "DesignatePrimaryAdmin" : "ReplacePrimaryAdmin", "Tenant", tenantId,
                JsonSerializer.Serialize(new Change(previous, target.UserId, request.Reason.Trim())));
        });

        return new PrimaryAdminResponse(tenantId, request.UserId);
    }

    private sealed record Change(long? Before, long After, string Reason);
}
