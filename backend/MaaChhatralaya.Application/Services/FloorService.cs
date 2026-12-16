using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

/// <summary>
/// Floor lifecycle. Lock order (shared with <see cref="WingService"/>):
/// Branch -> Wing (only when the floor has one) -> Floor, each row locked with
/// SELECT ... FOR UPDATE inside one transaction, always in this order. Hostel rows
/// are never locked here.
/// </summary>
public class FloorService : IFloorService
{
    internal const int MaxFloorNameLength = 100;

    private readonly IFloorRepository _floorRepository;
    private readonly IWingRepository _wingRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IAuditLogService _auditLogService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;

    public FloorService(
        IFloorRepository floorRepository,
        IWingRepository wingRepository,
        IBranchRepository branchRepository,
        IAuditLogService auditLogService,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService)
    {
        _floorRepository = floorRepository;
        _wingRepository = wingRepository;
        _branchRepository = branchRepository;
        _auditLogService = auditLogService;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
    }

    public async Task<Floor> CreateAsync(
        long branchId,
        long? wingId,
        int floorNumber,
        string floorName)
    {
        var tenantId = GetTenantId();
        ValidateName(floorName);

        var floor = new Floor
        {
            TenantId = tenantId,
            BranchId = branchId,
            WingId = wingId,
            FloorNumber = floorNumber,
            FloorName = floorName,
            // IsActive has a database default of true; a floor is always created
            // active and deactivated separately.
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Lock 1: Branch (a branch of another tenant is reported as missing).
            var branch = await _branchRepository.GetByIdForUpdateAsync(branchId, tenantId)
                ?? throw new NotFoundException("Branch not found.");
            if (!branch.IsActive)
            {
                throw new BusinessRuleException("Branch is inactive.");
            }

            // Lock 2: Wing. Wing deactivation takes Branch -> Wing too, so it
            // cannot deactivate the wing between this check and commit.
            if (wingId is long parentWingId)
            {
                var wing = await LockWingInBranchAsync(parentWingId, branchId, tenantId);
                if (!wing.IsActive)
                {
                    throw new BusinessRuleException("Wing is inactive.");
                }
            }

            // Inactive floors reserve their number.
            if (await _floorRepository.FloorNumberExistsAsync(
                    tenantId,
                    branchId,
                    wingId,
                    floorNumber))
            {
                throw StructureDuplicates.FloorNumber(wingId);
            }

            // The partial unique indexes remain the backstop; the repository
            // translates a violation to the same StructureDuplicates condition.
            await _floorRepository.AddAsync(floor);

            await _auditLogService.LogAsync(
                "Floor",
                "Create",
                "Floor",
                floor.FloorId,
                wingId is long auditWingId
                    ? $"Floor {floorNumber} '{floorName}' created under wing {auditWingId} of branch {branchId}."
                    : $"Floor {floorNumber} '{floorName}' created under branch {branchId} without a wing.");
        });

        return floor;
    }

    public async Task<Floor> UpdateAsync(
        long floorId,
        int floorNumber,
        string floorName)
    {
        var tenantId = GetTenantId();
        ValidateName(floorName);
        Floor? result = null;

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var current = await LockFloorWithParentsAsync(floorId, tenantId);
            var floor = current.Floor;

            if (floor.FloorNumber == floorNumber && floor.FloorName == floorName)
            {
                result = floor;
                return;
            }

            if (floor.FloorNumber != floorNumber &&
                await _floorRepository.FloorNumberExistsAsync(
                    tenantId,
                    floor.BranchId,
                    floor.WingId,
                    floorNumber,
                    floor.FloorId))
            {
                throw StructureDuplicates.FloorNumber(floor.WingId);
            }

            var updated = new Floor
            {
                FloorId = floor.FloorId,
                TenantId = floor.TenantId,
                BranchId = floor.BranchId,
                WingId = floor.WingId,
                FloorNumber = floorNumber,
                FloorName = floorName,
                IsActive = floor.IsActive,
                CreatedAt = floor.CreatedAt
            };

            if (!await _floorRepository.UpdateAsync(updated, tenantId))
            {
                throw FloorNotFound();
            }

            await _auditLogService.LogAsync(
                "Floor",
                "Update",
                "Floor",
                floor.FloorId,
                $"Floor updated: number {floor.FloorNumber} -> {floorNumber}, name '{floor.FloorName}' -> '{floorName}'.");

            result = updated;
        });

        return result!;
    }

    public async Task DeactivateAsync(long floorId)
    {
        var tenantId = GetTenantId();

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var floor = (await LockFloorWithParentsAsync(floorId, tenantId)).Floor;

            // Re-checked under the lock: an inactive floor is a no-op, not audited.
            if (!floor.IsActive)
            {
                return;
            }

            // Inactive rooms keep their FloorId and do not block.
            var activeRooms = await _floorRepository.CountActiveRoomsAsync(
                floor.FloorId,
                tenantId);
            if (activeRooms > 0)
            {
                throw new BusinessRuleException(
                    $"Floor cannot be deactivated while it has active rooms ({activeRooms}).");
            }

            if (!await _floorRepository.DeactivateAsync(floor.FloorId, tenantId))
            {
                return;
            }

            await _auditLogService.LogAsync(
                "Floor",
                "Deactivate",
                "Floor",
                floor.FloorId,
                $"Floor {floor.FloorNumber} '{floor.FloorName}' deactivated.");
        });
    }

    public async Task ReactivateAsync(long floorId)
    {
        var tenantId = GetTenantId();

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var (branch, wing, floor) = await LockFloorWithParentsAsync(floorId, tenantId);

            if (floor.IsActive)
            {
                return;
            }

            if (!branch.IsActive)
            {
                throw new BusinessRuleException("Branch is inactive.");
            }

            if (wing is not null && !wing.IsActive)
            {
                throw new BusinessRuleException("Wing is inactive.");
            }

            if (!await _floorRepository.ReactivateAsync(floor.FloorId, tenantId))
            {
                return;
            }

            await _auditLogService.LogAsync(
                "Floor",
                "Reactivate",
                "Floor",
                floor.FloorId,
                $"Floor {floor.FloorNumber} '{floor.FloorName}' reactivated.");
        });
    }

    public Task<Floor?> GetByIdAsync(long floorId) =>
        _floorRepository.GetByIdAsync(floorId, GetTenantId());

    public async Task<List<Floor>> ListByBranchAsync(
        long branchId,
        bool includeInactive = false)
    {
        var tenantId = GetTenantId();
        await EnsureBranchExistsAsync(branchId, tenantId);

        return await _floorRepository.ListByBranchAsync(
            tenantId,
            branchId,
            includeInactive);
    }

    public async Task<List<Floor>> ListByWingAsync(
        long branchId,
        long? wingId,
        bool includeInactive = false)
    {
        var tenantId = GetTenantId();
        await EnsureBranchExistsAsync(branchId, tenantId);

        if (wingId is long parentWingId &&
            await _wingRepository.GetByIdAsync(parentWingId, tenantId, branchId) is null)
        {
            throw WingNotFound();
        }

        return await _floorRepository.ListByWingAsync(
            tenantId,
            branchId,
            wingId,
            includeInactive);
    }

    /// <summary>
    /// Locks Branch -> Wing (if any) -> Floor in that order and returns the locked
    /// copies. The unlocked first read only discovers the parents; branch and wing
    /// of a floor never change, so the locked rows are the floor's real parents.
    /// </summary>
    private async Task<(Branch Branch, Wing? Wing, Floor Floor)> LockFloorWithParentsAsync(
        long floorId,
        long tenantId)
    {
        var unlocked = await _floorRepository.GetByIdAsync(floorId, tenantId)
            ?? throw FloorNotFound();

        var branch = await _branchRepository.GetByIdForUpdateAsync(unlocked.BranchId, tenantId)
            ?? throw new NotFoundException("Branch not found.");

        Wing? wing = null;
        if (unlocked.WingId is long wingId)
        {
            wing = await LockWingInBranchAsync(wingId, unlocked.BranchId, tenantId);
        }

        var floor = await _floorRepository.GetByIdForUpdateAsync(floorId, tenantId)
            ?? throw FloorNotFound();

        return (branch, wing, floor);
    }

    private async Task<Wing> LockWingInBranchAsync(
        long wingId,
        long branchId,
        long tenantId)
    {
        var wing = await _wingRepository.GetByIdForUpdateAsync(wingId, tenantId);

        // A wing of another tenant or of another branch is reported as missing.
        if (wing is null || wing.BranchId != branchId)
        {
            throw WingNotFound();
        }

        return wing;
    }

    private async Task EnsureBranchExistsAsync(long branchId, long tenantId)
    {
        _ = await _branchRepository.GetByIdAsync(branchId, tenantId)
            ?? throw new NotFoundException("Branch not found.");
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

    private static void ValidateName(string? floorName)
    {
        if (string.IsNullOrWhiteSpace(floorName))
        {
            throw new BusinessRuleException("Floor name is required.");
        }

        if (floorName.Length > MaxFloorNameLength)
        {
            throw new BusinessRuleException(
                $"Floor name cannot exceed {MaxFloorNameLength} characters.");
        }
    }

    private static NotFoundException FloorNotFound() => new("Floor not found.");

    private static NotFoundException WingNotFound() => new("Wing not found.");
}
