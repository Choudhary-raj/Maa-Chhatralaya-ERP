using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class SubscriptionRepository : ISubscriptionRepository
{
    private readonly HostelDbContext _context;

    public SubscriptionRepository(HostelDbContext context)
    {
        _context = context;
    }

    public async Task<bool> LockTenantAsync(long tenantId)
    {
        var tenant = await _context.Tenants
            .FromSqlInterpolated(
                $"SELECT * FROM tenants WHERE \"TenantId\" = {tenantId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync();

        return tenant is not null;
    }

    public Task<TenantSubscription?> GetSubscriptionAsync(long tenantId)
    {
        return _context.TenantSubscriptions
            .Include(subscription => subscription.Plan)
            .SingleOrDefaultAsync(
                subscription => subscription.TenantId == tenantId);
    }

    public Task<SubscriptionPlan?> GetPlanByIdAsync(long planId)
    {
        return _context.SubscriptionPlans
            .SingleOrDefaultAsync(plan =>
                plan.SubscriptionPlanId == planId);
    }

    public Task<SubscriptionPlan?> GetPlanByCodeAsync(string code)
    {
        return _context.SubscriptionPlans
            .SingleOrDefaultAsync(plan => plan.Code == code);
    }

    public async Task<IReadOnlyList<SubscriptionPlan>> GetPlansAsync()
    {
        return await _context.SubscriptionPlans
            .OrderBy(plan => plan.SubscriptionPlanId)
            .ToListAsync();
    }

    public async Task<SubscriptionUsage> GetUsageAsync(long tenantId)
    {
        return new SubscriptionUsage
        {
            ActiveUsers = await _context.Users.CountAsync(user =>
                user.TenantId == tenantId && user.IsActive),
            Students = await _context.Students.CountAsync(student =>
                student.TenantId == tenantId),
            Branches = await _context.Branches.CountAsync(branch =>
                branch.TenantId == tenantId && !branch.IsMainBranch),
            Hostels = await _context.Hostels.CountAsync(hostel =>
                hostel.TenantId == tenantId),
            ActiveBeds = await _context.Beds.CountAsync(bed =>
                bed.TenantId == tenantId && bed.IsActive)
        };
    }

    public async Task AddSubscriptionAsync(TenantSubscription subscription)
    {
        await _context.TenantSubscriptions.AddAsync(subscription);
        await _context.SaveChangesAsync();
    }

    public async Task AddPlanAsync(SubscriptionPlan plan)
    {
        await _context.SubscriptionPlans.AddAsync(plan);
        await _context.SaveChangesAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
