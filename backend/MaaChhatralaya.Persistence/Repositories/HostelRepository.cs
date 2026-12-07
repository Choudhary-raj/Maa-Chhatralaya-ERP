using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class HostelRepository : IHostelRepository
{
    private readonly HostelDbContext _context;

    public HostelRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Hostel hostel)
    {
        await _context.Hostels
            .AddAsync(hostel);

        await _context.SaveChangesAsync();
    }

    public async Task<List<Hostel>> GetAllAsync()
    {
        return await _context.Hostels
            .OrderBy(x => x.HostelId)
            .ToListAsync();
    }

    public async Task<Hostel?> GetByIdAsync(
    long hostelId)
{
    return await _context.Hostels
        .FirstOrDefaultAsync(
            x => x.HostelId == hostelId);
}

public async Task UpdateAsync(
    Hostel hostel)
{
    _context.Hostels.Update(hostel);

    await _context.SaveChangesAsync();
}

public async Task DeactivateAsync(
    Hostel hostel)
{
    hostel.IsActive = false;

    _context.Hostels.Update(hostel);

    await _context.SaveChangesAsync();
}

}
