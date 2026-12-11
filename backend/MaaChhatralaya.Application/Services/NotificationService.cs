using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class NotificationService
    : INotificationService
{
    private readonly INotificationRepository _repository;
    private readonly IUserRepository _userRepository;

    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditLogService _auditLogService;

    public NotificationService(
        INotificationRepository repository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IAuditLogService auditLogService)
    {
        _repository = repository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _auditLogService = auditLogService;
    }

    public async Task CreateForTenantAdminAsync(Notification notification)
    {
        if (notification.UserId == 0)
        {
            notification.UserId =
                await _userRepository.GetFirstActiveAdminIdAsync(_currentUserService.TenantId)
                ?? _currentUserService.UserId;
        }

        await CreateAsync(notification);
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

        await _auditLogService.LogAsync(
            "Notification",
            "Create",
            "Notification",
            notification.NotificationId,
            $"Notification '{notification.Title}' created for user {notification.UserId}.");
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
                _currentUserService.TenantId,
                _currentUserService.UserId);

        if (notification is null)
        {
            throw new NotFoundException(
                "Notification not found.");
        }

        notification.IsRead = true;

        notification.ReadAt =
            DateTime.UtcNow;

        await _repository.UpdateAsync(
            notification);

        await _repository.SaveChangesAsync();

        await _auditLogService.LogAsync(
            "Notification",
            "MarkAsRead",
            "Notification",
            notification.NotificationId,
            $"Notification '{notification.Title}' marked as read.");
    }
}