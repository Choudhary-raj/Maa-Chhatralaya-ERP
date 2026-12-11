using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class InventoryRepository
    : IInventoryRepository
{
    private readonly HostelDbContext _context;

    public InventoryRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        InventoryItem item)
    {
        await _context.InventoryItems
            .AddAsync(item);
    }

    public async Task<InventoryItem?> GetByIdAsync(
        long itemId,
        long tenantId)
    {
        return await _context.InventoryItems
            .FirstOrDefaultAsync(x =>
                x.ItemId == itemId &&
                x.TenantId == tenantId);
    }

    public async Task<List<InventoryItem>>
        GetAllAsync(
            long tenantId)
    {
        return await _context.InventoryItems
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.ItemName)
            .ToListAsync();
    }

    public Task UpdateAsync(
        InventoryItem item)
    {
        _context.InventoryItems.Update(item);

        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}