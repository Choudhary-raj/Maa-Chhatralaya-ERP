using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IInventoryService
{
    Task CreateAsync(
        InventoryItem item);

    Task<InventoryItem?> GetByIdAsync(
        long itemId);

    Task<List<InventoryItem>>
        GetAllAsync();

    Task UpdateAsync(
        InventoryItem item);
}