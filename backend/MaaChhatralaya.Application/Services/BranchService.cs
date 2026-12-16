using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class BranchService : IBranchService
{
    private readonly IBranchRepository _branchRepository;
    private readonly IHostelRepository _hostelRepository;
    private readonly IAuditLogService _auditLogService;
    private readonly IUnitOfWork _unitOfWork;

    private readonly ICurrentUserService _currentUserService;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IWingRepository _wingRepository;
    private readonly IFloorRepository _floorRepository;

    public BranchService(
        IBranchRepository branchRepository,
        IHostelRepository hostelRepository,
        IAuditLogService auditLogService,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService,
        ISubscriptionService subscriptionService,
        IWingRepository wingRepository,
        IFloorRepository floorRepository)
    {
        _branchRepository = branchRepository;
        _hostelRepository = hostelRepository;
        _auditLogService = auditLogService;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
        _subscriptionService = subscriptionService;
        _wingRepository = wingRepository;
        _floorRepository = floorRepository;
    }

    public async Task CreateAsync(
        Branch branch)
    {
        branch.TenantId =
            _currentUserService.TenantId;

        branch.CreatedAt =
            DateTime.UtcNow;

        branch.IsActive = true;

        if (branch.HostelId is not > 0)
        {
            throw new BusinessRuleException("A valid hostel is required.");
        }

        var hostelId = branch.HostelId.Value;

        await _subscriptionService.ExecuteCreateWithinQuotaAsync(
            branch.TenantId,
            SubscriptionQuota.Branches,
            async () =>
            {
                // Lock the parent hostel so a concurrent hostel deactivation
                // cannot leave an active branch under an inactive hostel.
                // A hostel of another tenant is reported exactly like a missing one.
                var hostel = await _hostelRepository.GetByIdForUpdateAsync(
                        hostelId,
                        branch.TenantId)
                    ?? throw new NotFoundException("Hostel not found.");
                if (!hostel.IsActive)
                {
                    throw new BusinessRuleException("Hostel is inactive.");
                }

                await _branchRepository.AddAsync(branch);

                await _auditLogService.LogAsync(
                    "Branch",
                    "Create",
                    "Branch",
                    branch.BranchId,
                    $"Branch {branch.BranchCode} created under hostel {hostelId}.");
            });
    }

    public async Task DeactivateAsync(long branchId)
    {
        var tenantId = _currentUserService.TenantId;

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var branch = await _branchRepository.GetByIdAsync(
                    branchId,
                    tenantId)
                ?? throw new NotFoundException("Branch not found.");

            if (branch.HostelId is long hostelId)
            {
                var hostel = await _hostelRepository.GetByIdForUpdateAsync(
                    hostelId,
                    tenantId);
                if (hostel is null)
                {
                    throw new NotFoundException("Hostel not found.");
                }
            }

            branch = await _branchRepository.GetByIdForUpdateAsync(
                    branchId,
                    tenantId)
                ?? throw new NotFoundException("Branch not found.");

            if (!branch.IsActive)
            {
                return;
            }

            if (branch.IsMainBranch)
            {
                if (branch.HostelId is not long mainHostelId ||
                    !await _branchRepository.HasOtherActiveBranchAsync(
                        mainHostelId,
                        tenantId,
                        branch.BranchId))
                {
                    throw new BusinessRuleException(
                        "A Main Branch can be deactivated only when another active branch exists in the same hostel.");
                }
            }

            // Active Wings or Floors block deactivation; inactive ones do not.
            // Wing/Floor create and reactivate lock this branch row first
            // (Branch -> Wing -> Floor), so the counts cannot change before commit.
            var activeWings = await _wingRepository.CountActiveByBranchAsync(
                branch.BranchId,
                tenantId);
            var activeFloors = await _floorRepository.CountActiveByBranchAsync(
                branch.BranchId,
                tenantId);
            if (activeWings > 0 || activeFloors > 0)
            {
                throw new BusinessRuleException(
                    $"Branch cannot be deactivated while it has active wings ({activeWings}) or floors ({activeFloors}).");
            }

            if (!await _branchRepository.DeactivateAsync(
                    branch.BranchId,
                    tenantId))
            {
                return;
            }

            await _auditLogService.LogAsync(
                "Branch",
                "Deactivate",
                "Branch",
                branch.BranchId,
                $"Branch {branch.BranchCode} manually deactivated.");
        });
    }

    public async Task ReactivateAsync(long branchId)
    {
        var tenantId = _currentUserService.TenantId;

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var branch = await _branchRepository.GetByIdAsync(
                    branchId,
                    tenantId)
                ?? throw new NotFoundException("Branch not found.");

            // Lock order Hostel -> Branch, exactly as in deactivation, so a
            // concurrent hostel deactivation cannot interleave with this check.
            Hostel? hostel = null;
            if (branch.HostelId is long hostelId)
            {
                hostel = await _hostelRepository.GetByIdForUpdateAsync(
                        hostelId,
                        tenantId)
                    ?? throw new NotFoundException("Hostel not found.");
            }

            branch = await _branchRepository.GetByIdForUpdateAsync(
                    branchId,
                    tenantId)
                ?? throw new NotFoundException("Branch not found.");

            if (branch.IsActive)
            {
                return;
            }

            // A legacy branch without a hostel has no parent to check.
            if (hostel is not null && !hostel.IsActive)
            {
                throw new BusinessRuleException("Hostel is inactive.");
            }

            if (!await _branchRepository.ReactivateAsync(
                    branch.BranchId,
                    tenantId))
            {
                return;
            }

            await _auditLogService.LogAsync(
                "Branch",
                "Reactivate",
                "Branch",
                branch.BranchId,
                branch.HostelId is long parentHostelId
                    ? $"Branch {branch.BranchCode} manually reactivated under hostel {parentHostelId}."
                    : $"Branch {branch.BranchCode} manually reactivated.");
        });
    }

    public async Task<Branch?> GetByIdAsync(
        long branchId)
    {
        return await _branchRepository
            .GetByIdAsync(
                branchId,
                _currentUserService.TenantId);
    }

    public async Task<List<Branch>> GetAllAsync()
    {
        return await _branchRepository
            .GetAllAsync(
                _currentUserService.TenantId);
    }
}