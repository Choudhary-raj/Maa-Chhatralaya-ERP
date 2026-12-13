using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class FeeDueReminderService
    : IFeeDueReminderService
{
    private readonly IStudentFeeAssignmentRepository
        _repository;

    private readonly INotificationRepository
        _notificationRepository;
    private readonly ITenantExecutionContext _tenantExecutionContext;
    private readonly IUnitOfWork _unitOfWork;

    public FeeDueReminderService(
        IStudentFeeAssignmentRepository repository,
        INotificationRepository notificationRepository,
        ITenantExecutionContext tenantExecutionContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _notificationRepository =
            notificationRepository;
        _tenantExecutionContext = tenantExecutionContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<int>
        ProcessRemindersAsync()
    {
        var today =
            DateTime.UtcNow.Date;
        var tenantId = _tenantExecutionContext.TenantId;
        if (tenantId <= 0)
        {
            throw new InvalidOperationException(
                "Tenant context is required to process fee reminders.");
        }

        var processed = 0;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var dueAssignments =
                await _repository.GetDueForReminderAsync(today, tenantId);

            foreach (var assignment in dueAssignments)
            {
                if (!await _repository.TryClaimReminderAsync(
                        assignment.Id,
                        tenantId,
                        today,
                        DateTime.UtcNow))
                {
                    continue;
                }

                await _notificationRepository
                    .AddAsync(
                        new Notification
                        {
                            TenantId =
                                assignment.TenantId,

                            UserId =
                                assignment.CreatedByUserId,

                            Title =
                                "Fee Due Reminder",

                            Message =
                                $"Student ID {assignment.StudentId} fee is due."
                        });

                processed++;
            }

            if (processed > 0)
            {
                await _notificationRepository.SaveChangesAsync();
            }
        });

        return processed;
    }
}