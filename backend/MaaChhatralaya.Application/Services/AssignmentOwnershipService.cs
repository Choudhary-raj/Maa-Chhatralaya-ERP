using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class AssignmentOwnershipService : IAssignmentOwnershipService
{
    private readonly IAssignmentOwnershipRepository _repository;
    private readonly IBranchRepository _branchRepository;
    private readonly ICurrentUserService _currentUserService;

    public AssignmentOwnershipService(
        IAssignmentOwnershipRepository repository,
        IBranchRepository branchRepository,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _branchRepository = branchRepository;
        _currentUserService = currentUserService;
    }

    public async Task CreateAsync(long assignmentId, long branchId, DateTime createdAt)
    {
        var tenantId = _currentUserService.TenantId;
        if (tenantId <= 0)
        {
            throw new BusinessRuleException("The authenticated user does not have a valid tenant context.");
        }

        var branch = await _branchRepository.GetByIdAsync(branchId, tenantId)
            ?? throw new NotFoundException("Branch not found.");
        if (!branch.IsActive)
        {
            throw new BusinessRuleException("The owning branch must be active.");
        }

        await _repository.AddAsync(new AssignmentOwnership
        {
            TenantId = tenantId,
            StudentFeeAssignmentId = assignmentId,
            BranchId = branchId,
            CreatedAt = createdAt,
            CreatedByUserId = _currentUserService.UserId
        });
        await _repository.SaveChangesAsync();
    }
}
