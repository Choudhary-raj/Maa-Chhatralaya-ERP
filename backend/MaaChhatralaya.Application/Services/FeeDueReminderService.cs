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

    public FeeDueReminderService(
        IStudentFeeAssignmentRepository repository,
        INotificationRepository notificationRepository)
    {
        _repository = repository;
        _notificationRepository =
            notificationRepository;
    }

    public async Task<int>
        ProcessRemindersAsync()
    {
        var today =
            DateTime.UtcNow.Date;

        var dueAssignments =
            await _repository.GetDueForReminderAsync(today);

        foreach (var assignment in dueAssignments)
        {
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

            assignment.ReminderSentAt =
                DateTime.UtcNow;
        }

        if (dueAssignments.Any())
        {
            await _notificationRepository
                .SaveChangesAsync();

            await _repository
                .SaveChangesAsync();
        }

        return dueAssignments.Count;
    }
}