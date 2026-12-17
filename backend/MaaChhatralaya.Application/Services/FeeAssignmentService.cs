using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.FeeAssignment;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class FeeAssignmentService
    : IFeeAssignmentService
{
    private readonly IStudentFeeAssignmentRepository
        _repository;

    private readonly IStudentRepository
        _studentRepository;

    private readonly IFeeStructureRepository
        _feeStructureRepository;

    private readonly ICurrentUserService
        _currentUserService;

    private readonly IAuditLogService
        _auditLogService;

    private readonly IAssignmentOwnershipService _ownershipService;
    private readonly IUnitOfWork _unitOfWork;

    public FeeAssignmentService(
        IStudentFeeAssignmentRepository repository,
        IStudentRepository studentRepository,
        IFeeStructureRepository feeStructureRepository,
        ICurrentUserService currentUserService,
        IAuditLogService auditLogService,
        IAssignmentOwnershipService ownershipService,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _studentRepository = studentRepository;
        _feeStructureRepository = feeStructureRepository;

        _currentUserService =
            currentUserService;

        _auditLogService =
            auditLogService;
        _ownershipService = ownershipService;
        _unitOfWork = unitOfWork;
    }

    public async Task AssignAsync(
        AssignFeeStructureRequest request)
    {
        var tenantId = GetTenantId();

        if (request.BranchId <= 0)
        {
            throw new BusinessRuleException("A valid owning branch is required.");
        }

        if (request.AssignedAmount < 0)
        {
            throw new BusinessRuleException("The assigned amount cannot be negative.");
        }

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var student = await _studentRepository.GetByIdForUpdateAsync(
                request.StudentId, tenantId);
            if (student is null)
            {
                throw new NotFoundException("Student not found.");
            }

            var feeStructure = await _feeStructureRepository.GetByIdAsync(
                request.FeeStructureId, tenantId);
            if (feeStructure is null)
            {
                throw new NotFoundException("Fee structure not found.");
            }

            var createdAt = DateTime.UtcNow;
            var assignment = new StudentFeeAssignment
            {
                TenantId = tenantId,
                StudentId = request.StudentId,
                FeeStructureId = request.FeeStructureId,
                AssignedAmount = request.AssignedAmount,
                EffectiveFrom = createdAt,
                DueDate = request.DueDate,
                ReminderSentAt = null,
                CreatedByUserId = _currentUserService.UserId,
                IsActive = true
            };

            await _repository.AddAsync(assignment);
            await _repository.SaveChangesAsync();
            await _ownershipService.CreateAsync(assignment.Id, request.BranchId, createdAt);

            await _auditLogService.LogAsync(
                moduleName: "Fee",
                actionName: "Assign",
                entityName: "StudentFeeAssignment",
                entityId: assignment.Id,
                description:
                    $"Fee structure {assignment.FeeStructureId} assigned to student {assignment.StudentId}; owning branch {request.BranchId}.");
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
}
