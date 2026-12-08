using MaaChhatralaya.Application.Common;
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

    private readonly ICurrentUserService
        _currentUserService;

    private readonly IAuditLogService
        _auditLogService;

    public FeeAssignmentService(
        IStudentFeeAssignmentRepository repository,
        ICurrentUserService currentUserService,
        IAuditLogService auditLogService)
    {
        _repository = repository;

        _currentUserService =
            currentUserService;

        _auditLogService =
            auditLogService;
    }

    public async Task AssignAsync(
        AssignFeeStructureRequest request)
    {
        var assignment =
            new StudentFeeAssignment
            {
                TenantId =
                    _currentUserService.TenantId,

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
}
