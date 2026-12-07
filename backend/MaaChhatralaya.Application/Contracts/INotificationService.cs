using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface INotificationService
{
    Task CreateAsync(
        Notification notification);

    Task<List<Notification>>
        GetMyNotificationsAsync();

    Task MarkAsReadAsync(
        long notificationId);
}