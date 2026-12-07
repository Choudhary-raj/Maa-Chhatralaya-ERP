using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class InventoryService
    : IInventoryService
{
    private readonly IInventoryRepository _repository;

    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditLogService _auditLogService;

    public InventoryService(
    IInventoryRepository repository,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService)
{
    _repository = repository;
    _currentUserService = currentUserService;
    _auditLogService = auditLogService;
}

    public async Task CreateAsync(
        InventoryItem item)
    {
        item.TenantId =
            _currentUserService.TenantId;

        item.CreatedAt =
            DateTime.UtcNow;

        await _repository.AddAsync(item);

        await _repository.SaveChangesAsync();
    await _auditLogService.LogAsync(
    "Inventory",
    "Create",
    "InventoryItem",
    item.ItemId,
    $"Inventory item '{item.ItemName}' added.");

    }

    public async Task<InventoryItem?> GetByIdAsync(
        long itemId)
    {
        return await _repository.GetByIdAsync(
            itemId,
            _currentUserService.TenantId);
    }

    public async Task<List<InventoryItem>>
        GetAllAsync()
    {
        return await _repository.GetAllAsync(
            _currentUserService.TenantId);
    }

    public async Task UpdateAsync(
    InventoryItem item)
{
    await _repository.UpdateAsync(item);

    await _repository.SaveChangesAsync();

    await _auditLogService.LogAsync(
        "Inventory",
        "Update",
        "InventoryItem",
        item.ItemId,
        $"Inventory item '{item.ItemName}' updated.");
}
}