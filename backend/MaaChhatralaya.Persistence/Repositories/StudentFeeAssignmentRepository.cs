using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class StudentFeeAssignmentRepository
    : IStudentFeeAssignmentRepository
{
    private readonly HostelDbContext _context;

    public StudentFeeAssignmentRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        StudentFeeAssignment assignment)
    {
        await _context.StudentFeeAssignments
            .AddAsync(assignment);
    }

    public async Task<StudentFeeAssignment?>
        GetActiveByStudentIdAsync(
            long studentId,
            long tenantId)
    {
        return await _context
            .StudentFeeAssignments
            .FirstOrDefaultAsync(x =>
                x.StudentId == studentId &&
                x.TenantId == tenantId &&
                x.IsActive);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task<List<StudentFeeAssignment>>
        GetAllActiveAsync(long tenantId)
    {
        return await _context
            .StudentFeeAssignments
            .Where(x =>
                x.TenantId == tenantId &&
                x.IsActive)
            .ToListAsync();
    }

    public async Task<List<StudentFeeAssignment>>
        GetDueForReminderAsync(DateTime asOfDateUtc)
    {
        return await _context.StudentFeeAssignments
            .Where(x =>
                x.IsActive &&
                x.ReminderSentAt == null &&
                x.DueDate.Date <= asOfDateUtc)
            .ToListAsync();
    }

}
