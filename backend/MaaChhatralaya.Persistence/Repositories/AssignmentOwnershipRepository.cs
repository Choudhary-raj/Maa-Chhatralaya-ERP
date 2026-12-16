using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class AssignmentOwnershipRepository : IAssignmentOwnershipRepository
{
    private readonly HostelDbContext _context;

    public AssignmentOwnershipRepository(HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(AssignmentOwnership ownership)
    {
        await _context.AssignmentOwnerships.AddAsync(ownership);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
