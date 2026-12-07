using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IInventoryRepository
{
    Task AddAsync(
        InventoryItem item);

    Task<InventoryItem?> GetByIdAsync(
        long itemId,
        long tenantId);

    Task<List<InventoryItem>>
        GetAllAsync(
            long tenantId);

    Task UpdateAsync(
        InventoryItem item);

    Task SaveChangesAsync();
}