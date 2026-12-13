using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class PromiseToPayReminderService
    : IPromiseToPayReminderService
{
    private readonly IRecoveryCaseRepository
        _recoveryRepository;

    private readonly INotificationRepository
        _notificationRepository;
    private readonly ITenantExecutionContext _tenantExecutionContext;
    private readonly IUnitOfWork _unitOfWork;

    public PromiseToPayReminderService(
        IRecoveryCaseRepository recoveryRepository,
        INotificationRepository notificationRepository,
        ITenantExecutionContext tenantExecutionContext,
        IUnitOfWork unitOfWork)
    {
        _recoveryRepository =
            recoveryRepository;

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
                "Tenant context is required to process promise-to-pay reminders.");
        }

        var processed = 0;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var dueCases = await _recoveryRepository
                .GetDueForReminderAsync(today, tenantId);

            foreach (var recoveryCase in dueCases)
            {
                if (!await _recoveryRepository.TryClaimReminderAsync(
                        recoveryCase.Id,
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
                                recoveryCase.TenantId,

                            UserId =
                                recoveryCase.CreatedByUserId,

                            Title =
                                "Promise To Pay Reminder",

                            Message =
                                $"Recovery case for Student ID {recoveryCase.StudentId} is due today."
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