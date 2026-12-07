using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class NotificationService
    : INotificationService
{
    private readonly INotificationRepository _repository;

    private readonly ICurrentUserService _currentUserService;

    public NotificationService(
        INotificationRepository repository,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _currentUserService = currentUserService;
    }

    public async Task CreateAsync(
        Notification notification)
    {
        notification.TenantId =
            _currentUserService.TenantId;

        notification.CreatedAt =
            DateTime.UtcNow;

        notification.IsRead = false;

        await _repository.AddAsync(
            notification);

        await _repository.SaveChangesAsync();
    }

    public async Task<List<Notification>>
        GetMyNotificationsAsync()
    {
        return await _repository
            .GetByUserIdAsync(
                _currentUserService.UserId,
                _currentUserService.TenantId);
    }

    public async Task MarkAsReadAsync(
        long notificationId)
    {
        var notification =
            await _repository.GetByIdAsync(
                notificationId,
                _currentUserService.TenantId);

        if (notification is null)
        {
            throw new Exception(
                "Notification not found.");
        }

        notification.IsRead = true;

        notification.ReadAt =
            DateTime.UtcNow;

        await _repository.UpdateAsync(
            notification);

        await _repository.SaveChangesAsync();
    }
}