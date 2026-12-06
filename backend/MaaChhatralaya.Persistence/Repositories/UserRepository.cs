using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly HostelDbContext _context;

    public UserRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(
        long userId,
        long tenantId)
    {
        return await _context.Users
            .FirstOrDefaultAsync(
                x =>
                    x.UserId == userId &&
                    x.TenantId == tenantId);
    }

    public async Task<User?> GetByUsernameAsync(
        string username)
    {
        return await _context.Users
            .FirstOrDefaultAsync(
                x => x.Username == username);
    }

    public async Task AddAsync(User user)
    {
        await _context.Users.AddAsync(user);

        await _context.SaveChangesAsync();
    }
}