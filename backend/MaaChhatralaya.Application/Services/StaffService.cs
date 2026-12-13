using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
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

    public StaffService(
        IStaffRepository staffRepository,
        ICurrentUserService currentUserService,
        IBusinessIdentifierGenerator identifierGenerator,
        IUnitOfWork unitOfWork,
        IBranchRepository branchRepository)
    {
        _staffRepository = staffRepository;
        _currentUserService = currentUserService;
        _identifierGenerator = identifierGenerator;
        _unitOfWork = unitOfWork;
        _branchRepository = branchRepository;
    }

    public async Task CreateAsync(Staff staff)
    {
        staff.TenantId = _currentUserService.TenantId;
        if (staff.TenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        staff.CreatedAt = DateTime.UtcNow;

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (staff.BranchId is long branchId)
            {
                if (branchId <= 0)
                {
                    throw new BusinessRuleException("A valid branch is required.");
                }

                if (await _branchRepository.GetByIdAsync(
                        branchId, staff.TenantId) is null)
                {
                    throw new NotFoundException("Branch not found.");
                }
            }

            staff.EmployeeCode = await _identifierGenerator.GenerateAsync(
                IdentifierType.Employee);
            await _staffRepository.AddAsync(staff);
        });
    }

    public Task<List<Staff>> GetAllAsync()
    {
        var tenantId = _currentUserService.TenantId;
        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        return _staffRepository.GetAllAsync(tenantId);
    }
}
