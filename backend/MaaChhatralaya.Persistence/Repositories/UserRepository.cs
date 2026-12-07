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

    public async Task AssignRoleAsync(
    long userId,
    long roleId)
{
    var user = await _context.Users
        .FirstOrDefaultAsync(
            x => x.UserId == userId);

    if (user is null)
{
    throw new Exception(
        "User not found");
}

    user.RoleId = roleId;

    await _context.SaveChangesAsync();
}

public async Task<List<User>> GetAllAsync()
{
    return await _context.Users
        .OrderBy(x => x.UserId)
        .ToListAsync();
}

public async Task UpdateAsync(User user)
{
    _context.Users.Update(user);

    await _context.SaveChangesAsync();
}

public async Task DeactivateAsync(User user)
{
    user.IsActive = false;

    _context.Users.Update(user);

    await _context.SaveChangesAsync();
}
}