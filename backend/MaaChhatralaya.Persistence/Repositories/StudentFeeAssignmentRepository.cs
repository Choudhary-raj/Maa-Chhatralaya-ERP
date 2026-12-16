using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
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

    public Task<List<StudentFeeAssignment>> GetPayableByStudentOrderedAsync(
        long studentId, long tenantId)
    {
        return _context.StudentFeeAssignments
            .AsNoTracking()
            .Where(item => item.StudentId == studentId &&
                item.TenantId == tenantId &&
                item.PayableStatus == FeeAssignmentPayableStatus.Payable)
            .OrderBy(item => item.EffectiveFrom)
            .ThenBy(item => item.Id)
            .ToListAsync();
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
        GetDueForReminderAsync(
            DateTime asOfDateUtc,
            long tenantId)
    {
        return await _context.StudentFeeAssignments
                .AsNoTracking()
            .Where(x =>
                x.TenantId == tenantId &&
                x.IsActive &&
                x.ReminderSentAt == null &&
                x.DueDate.Date <= asOfDateUtc)
            .OrderBy(x => x.Id)
            .ToListAsync();
    }

    public async Task<bool> TryClaimReminderAsync(
        long assignmentId,
        long tenantId,
        DateTime asOfDateUtc,
        DateTime reminderSentAtUtc)
    {
        var updated = await _context.StudentFeeAssignments
            .Where(x =>
                x.Id == assignmentId &&
                x.TenantId == tenantId &&
                x.IsActive &&
                x.ReminderSentAt == null &&
                x.DueDate.Date <= asOfDateUtc)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.ReminderSentAt, reminderSentAtUtc));

        return updated == 1;
    }
}
