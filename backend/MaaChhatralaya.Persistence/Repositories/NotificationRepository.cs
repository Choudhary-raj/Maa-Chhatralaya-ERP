using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class NotificationRepository
    : INotificationRepository
{
    private readonly HostelDbContext _context;

    public NotificationRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Notification notification)
    {
        await _context.Notifications
            .AddAsync(notification);
    }

    public async Task<Notification?> GetByIdAsync(
        long notificationId,
        long tenantId)
    {
        return await _context.Notifications
            .FirstOrDefaultAsync(x =>
                x.NotificationId == notificationId &&
                x.TenantId == tenantId);
    }

    public async Task<List<Notification>>
        GetByUserIdAsync(
            long userId,
            long tenantId)
    {
        return await _context.Notifications
            .Where(x =>
                x.UserId == userId &&
                x.TenantId == tenantId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public Task UpdateAsync(
        Notification notification)
    {
        _context.Notifications.Update(notification);

        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}