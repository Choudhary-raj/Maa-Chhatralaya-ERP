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

    public PromiseToPayReminderService(
        IRecoveryCaseRepository recoveryRepository,
        INotificationRepository notificationRepository)
    {
        _recoveryRepository =
            recoveryRepository;

        _notificationRepository =
            notificationRepository;
    }

    public async Task<int>
        ProcessRemindersAsync()
    {
        var today =
            DateTime.UtcNow.Date;

        var cases =
            await _recoveryRepository
                .GetAllAsync();

        var dueCases =
            cases.Where(x =>
                x.PromiseToPayDate.HasValue &&
                x.PromiseToPayDate.Value.Date == today &&
                x.Status != "Recovered" &&
                x.ReminderSentAt == null)
            .ToList();

        foreach (var recoveryCase in dueCases)
        {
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

            recoveryCase.ReminderSentAt =
                DateTime.UtcNow;
        }

        if (dueCases.Any())
        {
            await _notificationRepository
                .SaveChangesAsync();

            await _recoveryRepository
                .SaveChangesAsync();
        }

        return dueCases.Count;
    }
}