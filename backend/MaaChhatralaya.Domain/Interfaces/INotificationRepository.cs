using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface INotificationRepository
{
    Task AddAsync(
        Notification notification);

    Task<Notification?> GetByIdAsync(
        long notificationId,
        long tenantId,
        long userId);

    Task<List<Notification>>
        GetByUserIdAsync(
            long userId,
            long tenantId);

    Task UpdateAsync(
        Notification notification);

    Task SaveChangesAsync();
}