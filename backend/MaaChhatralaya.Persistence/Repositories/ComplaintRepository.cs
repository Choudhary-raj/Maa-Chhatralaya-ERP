using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class ComplaintRepository
    : IComplaintRepository
{
    private readonly HostelDbContext _context;

    public ComplaintRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Complaint complaint)
    {
        await _context.Complaints
            .AddAsync(complaint);
    }

    public async Task<Complaint?> GetByIdAsync(
        long complaintId,
        long tenantId)
    {
        return await _context.Complaints
            .FirstOrDefaultAsync(x =>
                x.ComplaintId == complaintId &&
                x.TenantId == tenantId);
    }

    public async Task<List<Complaint>> GetAllAsync(
        long tenantId)
    {
        return await _context.Complaints
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<Complaint>>
        GetByStudentIdAsync(
            long studentId,
            long tenantId)
    {
        return await _context.Complaints
            .Where(x =>
                x.StudentId == studentId &&
                x.TenantId == tenantId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public Task UpdateAsync(
        Complaint complaint)
    {
        _context.Complaints.Update(complaint);

        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}