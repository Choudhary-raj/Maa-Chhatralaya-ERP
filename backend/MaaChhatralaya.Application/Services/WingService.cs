using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

/// <summary>
/// Wing lifecycle. Lock order for the optional structure, used by every mutating
/// Wing and Floor operation: Branch -> Wing -> Floor (rows locked with
/// SELECT ... FOR UPDATE, always in this order, never the reverse). The existing
/// Hostel -> Branch order is unchanged; these services never lock a hostel row, so
/// a hostel cascade that holds the hostel lock and updates branch rows cannot form
/// a cycle with them.
/// </summary>
public class WingService : IWingService
{
    internal const int MaxWingNameLength = 200;
    internal const int MaxWingCodeLength = 50;

    private readonly IWingRepository _wingRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IAuditLogService _auditLogService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;

    public WingService(
        IWingRepository wingRepository,
        IBranchRepository branchRepository,
        IAuditLogService auditLogService,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService)
    {
        _wingRepository = wingRepository;
        _branchRepository = branchRepository;
        _auditLogService = auditLogService;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
    }

    public async Task<Wing> CreateAsync(
        long branchId,
        string wingName,
        string? wingCode)
    {
        var tenantId = GetTenantId();
        ValidateName(wingName);
        var code = NormalizeCode(wingCode);
        var normalizedName = WingNameNormalizer.Normalize(wingName);

        var wing = new Wing
        {
            TenantId = tenantId,
            BranchId = branchId,
            WingName = wingName,
            WingCode = code,
            // IsActive has a database default of true; a wing is always created
            // active and deactivated separately.
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Lock 1: Branch. Serializes with branch deactivation and with every
            // other wing/floor change in the branch.
            await LockActiveBranchAsync(branchId, tenantId);

            await EnsureUniqueAsync(tenantId, branchId, normalizedName, code, null);

            // The unique indexes remain the backstop: a violation is translated by
            // the repository to the same StructureDuplicates condition.
            await _wingRepository.AddAsync(wing);

            await _auditLogService.LogAsync(
                "Wing",
                "Create",
                "Wing",
                wing.WingId,
                code is null
                    ? $"Wing '{wing.WingName}' created under branch {branchId}."
                    : $"Wing '{wing.WingName}' ({code}) created under branch {branchId}.");
        });

        return wing;
    }

    public async Task<Wing> UpdateAsync(
        long wingId,
        string wingName,
        string? wingCode)
    {
        var tenantId = GetTenantId();
        ValidateName(wingName);
        var code = NormalizeCode(wingCode);
        var normalizedName = WingNameNormalizer.Normalize(wingName);
        Wing? result = null;

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var branchId = (await _wingRepository.GetByIdAsync(wingId, tenantId)
                ?? throw WingNotFound()).BranchId;

            // Lock order Branch -> Wing.
            _ = await _branchRepository.GetByIdForUpdateAsync(branchId, tenantId)
                ?? throw new NotFoundException("Branch not found.");
            var current = await _wingRepository.GetByIdForUpdateAsync(wingId, tenantId)
                ?? throw WingNotFound();

            if (current.WingName == wingName && current.WingCode == code)
            {
                result = current;
                return;
            }

            await EnsureUniqueAsync(tenantId, branchId, normalizedName, code, wingId);

            var updated = new Wing
            {
                WingId = current.WingId,
                TenantId = current.TenantId,
                BranchId = current.BranchId,
                WingName = wingName,
                WingCode = code,
                IsActive = current.IsActive,
                CreatedAt = current.CreatedAt
            };

            if (!await _wingRepository.UpdateAsync(updated, tenantId))
            {
                throw WingNotFound();
            }

            await _auditLogService.LogAsync(
                "Wing",
                "Update",
                "Wing",
                current.WingId,
                $"Wing updated: name '{current.WingName}' -> '{wingName}', code '{current.WingCode ?? "-"}' -> '{code ?? "-"}'.");

            result = updated;
        });

        return result!;
    }

    public async Task DeactivateAsync(long wingId)
    {
        var tenantId = GetTenantId();

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var branchId = (await _wingRepository.GetByIdAsync(wingId, tenantId)
                ?? throw WingNotFound()).BranchId;

            // Lock order Branch -> Wing. Floor creation and floor reactivation in
            // this wing take the same two locks in the same order, so the
            // active-floor count below cannot be invalidated before commit.
            _ = await _branchRepository.GetByIdForUpdateAsync(branchId, tenantId)
                ?? throw new NotFoundException("Branch not found.");
            var wing = await _wingRepository.GetByIdForUpdateAsync(wingId, tenantId)
                ?? throw WingNotFound();

            // Re-checked under the lock: an inactive wing is a no-op, not audited.
            if (!wing.IsActive)
            {
                return;
            }

            var activeFloors = await _wingRepository.CountActiveFloorsAsync(
                wing.WingId,
                tenantId);
            if (activeFloors > 0)
            {
                throw new BusinessRuleException(
                    $"Wing cannot be deactivated while it has active floors ({activeFloors}).");
            }

            if (!await _wingRepository.DeactivateAsync(wing.WingId, tenantId))
            {
                return;
            }

            await _auditLogService.LogAsync(
                "Wing",
                "Deactivate",
                "Wing",
                wing.WingId,
                $"Wing '{wing.WingName}' deactivated.");
        });
    }

    public async Task ReactivateAsync(long wingId)
    {
        var tenantId = GetTenantId();

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var branchId = (await _wingRepository.GetByIdAsync(wingId, tenantId)
                ?? throw WingNotFound()).BranchId;

            // Lock order Branch -> Wing, so a concurrent branch deactivation cannot
            // interleave with the parent check.
            var branch = await _branchRepository.GetByIdForUpdateAsync(branchId, tenantId)
                ?? throw new NotFoundException("Branch not found.");
            var wing = await _wingRepository.GetByIdForUpdateAsync(wingId, tenantId)
                ?? throw WingNotFound();

            if (wing.IsActive)
            {
                return;
            }

            if (!branch.IsActive)
            {
                throw new BusinessRuleException("Branch is inactive.");
            }

            if (!await _wingRepository.ReactivateAsync(wing.WingId, tenantId))
            {
                return;
            }

            await _auditLogService.LogAsync(
                "Wing",
                "Reactivate",
                "Wing",
                wing.WingId,
                $"Wing '{wing.WingName}' reactivated under branch {branchId}.");
        });
    }

    public Task<Wing?> GetByIdAsync(long wingId) =>
        _wingRepository.GetByIdAsync(wingId, GetTenantId());

    public async Task<List<Wing>> ListByBranchAsync(
        long branchId,
        bool includeInactive = false)
    {
        var tenantId = GetTenantId();
        _ = await _branchRepository.GetByIdAsync(branchId, tenantId)
            ?? throw new NotFoundException("Branch not found.");

        return await _wingRepository.ListByBranchAsync(
            tenantId,
            branchId,
            includeInactive);
    }

    private async Task LockActiveBranchAsync(long branchId, long tenantId)
    {
        // A branch of another tenant is reported exactly like a missing one.
        var branch = await _branchRepository.GetByIdForUpdateAsync(branchId, tenantId)
            ?? throw new NotFoundException("Branch not found.");

        // An active branch implies an active hostel: hostel deactivation cascades
        // to its branches and branch reactivation requires an active hostel.
        if (!branch.IsActive)
        {
            throw new BusinessRuleException("Branch is inactive.");
        }
    }

    private async Task EnsureUniqueAsync(
        long tenantId,
        long branchId,
        string normalizedName,
        string? code,
        long? excludingWingId)
    {
        // Inactive wings reserve their name and code (D4).
        if (await _wingRepository.NameExistsAsync(
                tenantId,
                branchId,
                normalizedName,
                excludingWingId))
        {
            throw StructureDuplicates.WingName();
        }

        if (await _wingRepository.WingCodeExistsAsync(
                tenantId,
                branchId,
                code,
                excludingWingId))
        {
            throw StructureDuplicates.WingCode();
        }
    }

    private long GetTenantId()
    {
        var tenantId = _currentUserService.TenantId;
        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        return tenantId;
    }

    private static void ValidateName(string? wingName)
    {
        if (WingNameNormalizer.Normalize(wingName).Length == 0)
        {
            throw new BusinessRuleException("Wing name is required.");
        }

        if (wingName!.Length > MaxWingNameLength)
        {
            throw new BusinessRuleException(
                $"Wing name cannot exceed {MaxWingNameLength} characters.");
        }
    }

    /// <summary>Wing code is optional: trimmed, and blank means no code.</summary>
    private static string? NormalizeCode(string? wingCode)
    {
        var code = wingCode?.Trim();
        if (string.IsNullOrEmpty(code))
        {
            return null;
        }

        if (code.Length > MaxWingCodeLength)
        {
            throw new BusinessRuleException(
                $"Wing code cannot exceed {MaxWingCodeLength} characters.");
        }

        return code;
    }

    private static NotFoundException WingNotFound() => new("Wing not found.");
}
