using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class HostelService : IHostelService
{
    private readonly IHostelRepository _hostelRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IAuditLogService _auditLogService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISubscriptionService _subscriptionService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IWingRepository _wingRepository;
    private readonly IFloorRepository _floorRepository;

    public HostelService(
        IHostelRepository hostelRepository,
        IBranchRepository branchRepository,
        IAuditLogService auditLogService,
        IUnitOfWork unitOfWork,
        ISubscriptionService subscriptionService,
        ICurrentUserService currentUserService,
        IWingRepository wingRepository,
        IFloorRepository floorRepository)
    {
        _hostelRepository = hostelRepository;
        _branchRepository = branchRepository;
        _auditLogService = auditLogService;
        _unitOfWork = unitOfWork;
        _subscriptionService = subscriptionService;
        _currentUserService = currentUserService;
        _wingRepository = wingRepository;
        _floorRepository = floorRepository;
    }

    public async Task CreateAsync(
        Hostel hostel)
    {
        ValidateHostelCodeLength(hostel.HostelCode);
        var normalizedName =
            HostelNameNormalizer.Normalize(hostel.HostelName);

        await _subscriptionService.ExecuteCreateWithinQuotaAsync(
            hostel.TenantId,
            SubscriptionQuota.Hostels,
            async () =>
            {
                if (await _hostelRepository.NameExistsAsync(
                        hostel.TenantId,
                        normalizedName))
                {
                    throw DuplicateHostelNameException();
                }

                if (await _hostelRepository.HostelCodeExistsAsync(
                        hostel.TenantId,
                        hostel.HostelCode))
                {
                    throw DuplicateHostelCodeException();
                }

                await _hostelRepository.AddAsync(hostel);
                if (hostel.TimeZone != Hostel.DefaultTimeZone)
                {
                    await LogTimeZoneAsync(
                        hostel.TenantId,
                        hostel.HostelId,
                        $"Hostel time zone set to {hostel.TimeZone}.");
                }
                await _branchRepository.AddAsync(new Branch
                {
                    TenantId = hostel.TenantId,
                    HostelId = hostel.HostelId,
                    BranchCode = $"{hostel.HostelCode}-MAIN",
                    BranchName = "Main Branch",
                    IsMainBranch = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
            });
    }

    public async Task<bool> ProvisionMissingMainBranchAsync(
        long hostelId)
    {
        var tenantId = GetTenantId();
        var created = false;

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var hostel = await _hostelRepository.GetByIdForUpdateAsync(
                    hostelId,
                    tenantId)
                ?? throw new NotFoundException("Hostel not found.");

            if (await _branchRepository.MainBranchExistsAsync(
                    hostel.HostelId,
                    tenantId))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(hostel.HostelCode))
            {
                throw new BusinessRuleException(
                    "A Hostel code is required to provision its Main Branch.");
            }

            ValidateHostelCodeLength(hostel.HostelCode);

            if (await _hostelRepository.HostelCodeExistsAsync(
                    tenantId,
                    hostel.HostelCode,
                    hostel.HostelId))
            {
                throw DuplicateHostelCodeException();
            }

            await _branchRepository.AddAsync(new Branch
            {
                TenantId = tenantId,
                HostelId = hostel.HostelId,
                BranchCode = $"{hostel.HostelCode}-MAIN",
                BranchName = "Main Branch",
                IsMainBranch = true,
                IsActive = hostel.IsActive,
                CreatedAt = DateTime.UtcNow
            });

            created = true;
        });

        return created;
    }

    public async Task<List<Hostel>> GetAllAsync()
    {
        return await _hostelRepository
            .GetAllAsync(GetTenantId());
    }

    public async Task<Hostel?> GetByIdAsync(
        long hostelId)
    {
        return await _hostelRepository
            .GetByIdAsync(hostelId, GetTenantId());
    }

    public async Task UpdateAsync(
        Hostel hostel,
        string? timeZone = null)
    {
        var tenantId = GetTenantId();
        var current = await _hostelRepository.GetByIdAsync(
            hostel.HostelId,
            tenantId);
        if (current is null)
        {
            throw new NotFoundException("Hostel not found.");
        }

        ValidateHostelCodeLength(hostel.HostelCode);

        var normalizedName =
            HostelNameNormalizer.Normalize(hostel.HostelName);
        if (await _hostelRepository.NameExistsAsync(
                tenantId,
                normalizedName,
                hostel.HostelId))
        {
            throw DuplicateHostelNameException();
        }

        if (await _hostelRepository.HostelCodeExistsAsync(
                tenantId,
                hostel.HostelCode,
                hostel.HostelId))
        {
            throw DuplicateHostelCodeException();
        }

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Read the stored row under lock: the tracked entity may already hold new values.
            var stored = await _hostelRepository.GetByIdForUpdateAsync(
                    hostel.HostelId,
                    tenantId)
                ?? throw new NotFoundException("Hostel not found.");

            hostel.TimeZone = timeZone ?? stored.TimeZone;

            if (!await _hostelRepository.UpdateAsync(hostel, tenantId))
            {
                throw new NotFoundException("Hostel not found.");
            }

            if (hostel.TimeZone != stored.TimeZone)
            {
                await LogTimeZoneAsync(
                    tenantId,
                    hostel.HostelId,
                    $"Hostel time zone changed from {stored.TimeZone} to {hostel.TimeZone}.");
            }
        });
    }

    private Task LogTimeZoneAsync(long tenantId, long hostelId, string description) =>
        _auditLogService.LogForUserAsync(
            _currentUserService.UserId,
            tenantId,
            "Hostel",
            "TimeZone",
            "Hostel",
            hostelId,
            description);

    public async Task DeactivateAsync(
        Hostel hostel)
    {
        var tenantId = GetTenantId();

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Branch creation and manual branch deactivation lock the same
            // row, so the cascade is serialized with both operations.
            var current = await _hostelRepository.GetByIdForUpdateAsync(
                    hostel.HostelId,
                    tenantId)
                ?? throw new NotFoundException("Hostel not found.");

            var wasActive = current.IsActive;
            if (wasActive)
            {
                // An already-inactive hostel keeps the idempotent path unchanged.
                await EnsureNoActiveStructureAsync(current.HostelId, tenantId);
            }

            if (wasActive &&
                !await _hostelRepository.DeactivateAsync(current.HostelId, tenantId))
            {
                throw new NotFoundException("Hostel not found.");
            }

            // Only branches that are still active change; students, rooms,
            // allocations and financial history are left untouched.
            var branchIds = await _branchRepository.DeactivateActiveByHostelAsync(
                current.HostelId,
                tenantId);

            foreach (var branchId in branchIds)
            {
                await _auditLogService.LogAsync(
                    "Branch",
                    "Deactivate",
                    "Branch",
                    branchId,
                    $"Branch deactivated because parent hostel {current.HostelId} was deactivated.");
            }

            if (wasActive)
            {
                await _auditLogService.LogAsync(
                    "Hostel",
                    "Deactivate",
                    "Hostel",
                    current.HostelId,
                    branchIds.Count == 0
                        ? "Hostel deactivated; no active child branches."
                        : $"Hostel deactivated; child branches deactivated: {string.Join(", ", branchIds)}.");
            }
        });
    }

    public async Task ReactivateAsync(
        long hostelId)
    {
        var tenantId = GetTenantId();

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Same row lock as deactivation, branch creation and branch
            // reactivation, so all of them are serialized per hostel.
            var current = await _hostelRepository.GetByIdForUpdateAsync(
                    hostelId,
                    tenantId)
                ?? throw new NotFoundException("Hostel not found.");

            if (current.IsActive)
            {
                return;
            }

            if (!await _hostelRepository.ReactivateAsync(current.HostelId, tenantId))
            {
                throw new NotFoundException("Hostel not found.");
            }

            // Child branches are never reactivated automatically; each one
            // must be reactivated manually.
            var inactiveBranchCount = await _branchRepository.CountInactiveByHostelAsync(
                current.HostelId,
                tenantId);

            await _auditLogService.LogAsync(
                "Hostel",
                "Reactivate",
                "Hostel",
                current.HostelId,
                $"Hostel reactivated; child branches remain inactive until reactivated manually (inactive child branches: {inactiveBranchCount}).");
        });
    }

    // Active Wings or Floors under any branch of the hostel block deactivation
    // (approved 2026-12-16; overrides the unconditional cascade only for this
    // precondition). The hostel's branches are locked in ascending BranchId order
    // after the hostel row (Hostel -> Branch). Wing/Floor create and reactivate
    // lock their branch row first, so the counts cannot change before commit.
    private async Task EnsureNoActiveStructureAsync(
        long hostelId,
        long tenantId)
    {
        var branchIds = await _branchRepository.LockByHostelAsync(
            hostelId,
            tenantId);

        var activeWings = 0;
        var activeFloors = 0;
        foreach (var branchId in branchIds)
        {
            activeWings += await _wingRepository.CountActiveByBranchAsync(
                branchId,
                tenantId);
            activeFloors += await _floorRepository.CountActiveByBranchAsync(
                branchId,
                tenantId);
        }

        if (activeWings > 0 || activeFloors > 0)
        {
            throw new BusinessRuleException(
                $"Hostel cannot be deactivated while its branches have active wings ({activeWings}) or floors ({activeFloors}).");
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

    private static BusinessRuleException DuplicateHostelNameException() =>
        new("A hostel with this name already exists in the tenant.");

    private static BusinessRuleException DuplicateHostelCodeException() =>
        new("A hostel with this code already exists in the tenant.");

    private static void ValidateHostelCodeLength(string? hostelCode)
    {
        if (hostelCode is not null &&
            hostelCode.Length > Hostel.MaxHostelCodeLength)
        {
            throw new BusinessRuleException(
                $"Hostel code cannot exceed {Hostel.MaxHostelCodeLength} characters.");
        }
    }
}