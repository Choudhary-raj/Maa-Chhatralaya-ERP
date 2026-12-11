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

    public FeeAssignmentService(
        IStudentFeeAssignmentRepository repository,
        IStudentRepository studentRepository,
        IFeeStructureRepository feeStructureRepository,
        ICurrentUserService currentUserService,
        IAuditLogService auditLogService)
    {
        _repository = repository;
        _studentRepository = studentRepository;
        _feeStructureRepository = feeStructureRepository;

        _currentUserService =
            currentUserService;

        _auditLogService =
            auditLogService;
    }

    public async Task AssignAsync(
        AssignFeeStructureRequest request)
    {
        var tenantId = GetTenantId();

        var student =
            await _studentRepository.GetByIdAsync(
                request.StudentId,
                tenantId);

        if (student is null)
        {
            throw new NotFoundException(
                "Student not found.");
        }

        var feeStructure =
            await _feeStructureRepository.GetByIdAsync(
                request.FeeStructureId,
                tenantId);

        if (feeStructure is null)
        {
            throw new NotFoundException(
                "Fee structure not found.");
        }

        var assignment =
            new StudentFeeAssignment
            {
                TenantId = tenantId,

                StudentId =
                    request.StudentId,

                FeeStructureId =
                    request.FeeStructureId,

                AssignedAmount =
                    request.AssignedAmount,

                EffectiveFrom =
                    DateTime.UtcNow,

                DueDate =
                    request.DueDate,

                ReminderSentAt = null,

                CreatedByUserId =
                    _currentUserService.UserId,

                IsActive = true
            };

        await _repository.AddAsync(
            assignment);

        await _repository.SaveChangesAsync();

        await _auditLogService.LogAsync(
            moduleName: "Fee",
            actionName: "Assign",
            entityName: "StudentFeeAssignment",
            entityId: assignment.Id,
            description:
                $"Fee structure {assignment.FeeStructureId} assigned to student {assignment.StudentId}");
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
