using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Staff;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class StaffService : IStaffService
{
    private readonly IStaffRepository _staffRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IBusinessIdentifierGenerator _identifierGenerator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBranchRepository _branchRepository;
    private readonly IAuditLogService _auditLogService;

    public StaffService(
        IStaffRepository staffRepository,
        ICurrentUserService currentUserService,
        IBusinessIdentifierGenerator identifierGenerator,
        IUnitOfWork unitOfWork,
        IBranchRepository branchRepository,
        IAuditLogService auditLogService)
    {
        _staffRepository = staffRepository;
        _currentUserService = currentUserService;
        _identifierGenerator = identifierGenerator;
        _unitOfWork = unitOfWork;
        _branchRepository = branchRepository;
        _auditLogService = auditLogService;
    }

    public async Task<CreateStaffResponse> CreateAsync(Staff staff)
    {
        staff.TenantId = _currentUserService.TenantId;
        if (staff.TenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        staff.CreatedAt = DateTime.UtcNow;
        staff.IsActive = true;

        Branch? branch = null;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            branch = await GetBranchAsync(staff.BranchId, staff.TenantId);

            staff.EmployeeCode = await _identifierGenerator.GenerateAsync(
                IdentifierType.Employee);
            await _staffRepository.AddAsync(staff);
        });
        return ToResponse(staff, branch);
    }

    public async Task<List<CreateStaffResponse>> GetAllAsync(
        long? branchId = null, bool? isActive = null)
    {
        var tenantId = GetTenantId();
        var staff = await _staffRepository.GetAllAsync(tenantId, branchId, isActive);
        if (staff.Count == 0)
        {
            return [];
        }

        var branches = (await _branchRepository.GetAllAsync(tenantId))
            .ToDictionary(branch => branch.BranchId);
        return staff.Select(record =>
            ToResponse(record, record.BranchId is long id &&
                branches.TryGetValue(id, out var branch) ? branch : null))
            .ToList();
    }

    public async Task<CreateStaffResponse> UpdateAsync(
        long staffId, UpdateStaffRequest request)
    {
        var tenantId = GetTenantId();
        CreateStaffResponse? response = null;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var staff = await _staffRepository.GetByIdAsync(staffId, tenantId)
                ?? throw new NotFoundException("Staff not found.");
            if (!staff.IsActive && request.BranchId is not null &&
                request.BranchId != staff.BranchId)
            {
                throw new BusinessRuleException(
                    "Inactive staff cannot receive a new branch assignment.");
            }
            var branch = await GetBranchAsync(request.BranchId, tenantId);
            if (!await _staffRepository.UpdateAsync(
                    staffId, tenantId, request.FullName, request.BranchId))
            {
                var current = await _staffRepository.GetByIdAsync(staffId, tenantId)
                    ?? throw new NotFoundException("Staff not found.");
                if (!current.IsActive && request.BranchId is not null &&
                    request.BranchId != current.BranchId)
                {
                    throw new BusinessRuleException(
                        "Inactive staff cannot receive a new branch assignment.");
                }
                throw new BusinessRuleException("The staff update could not be completed.");
            }

            staff = await _staffRepository.GetByIdAsync(staffId, tenantId)
                ?? throw new NotFoundException("Staff not found.");
            response = ToResponse(staff, branch);
        });
        return response ?? throw new InvalidOperationException(
            "The staff update transaction did not produce a response.");
    }

    public async Task DeactivateAsync(long staffId)
    {
        var tenantId = GetTenantId();
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (await _staffRepository.DeactivateAsync(staffId, tenantId))
            {
                await _auditLogService.LogAsync(
                    "Staff", "Deactivate", "Staff", staffId, "Staff deactivated.");
                return;
            }

            if (await _staffRepository.GetByIdAsync(staffId, tenantId) is null)
            {
                throw new NotFoundException("Staff not found.");
            }
        });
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

    private async Task<Branch?> GetBranchAsync(long? branchId, long tenantId)
    {
        if (branchId is null)
        {
            return null;
        }
        if (branchId <= 0)
        {
            throw new BusinessRuleException("A valid branch is required.");
        }

        return await _branchRepository.GetByIdAsync(branchId.Value, tenantId)
            ?? throw new NotFoundException("Branch not found.");
    }

    private static CreateStaffResponse ToResponse(Staff staff, Branch? branch)
    {
        return new CreateStaffResponse
        {
            StaffId = staff.Id,
            EmployeeCode = staff.EmployeeCode,
            FullName = staff.FullName,
            IsActive = staff.IsActive,
            TenantId = staff.TenantId,
            BranchId = staff.BranchId,
            BranchCode = branch?.BranchCode,
            BranchName = branch?.BranchName
        };
    }
}
