using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class FeeTransactionRepository
    : IFeeTransactionRepository
{
    private readonly HostelDbContext _context;

    public FeeTransactionRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        FeeTransaction transaction)
    {
        await _context
            .FeeTransactions
            .AddAsync(transaction);
    }

    public async Task AddAllocationsAsync(IEnumerable<PaymentAllocation> allocations)
    {
        await _context.PaymentAllocations.AddRangeAsync(allocations);
    }

    public Task<Dictionary<long, decimal>> GetAllocatedAmountsByStudentAsync(
        long studentId, long tenantId)
    {
        return (from allocation in _context.PaymentAllocations
                join assignment in _context.StudentFeeAssignments
                    on allocation.StudentFeeAssignmentId equals assignment.Id
                where allocation.TenantId == tenantId &&
                    assignment.TenantId == tenantId &&
                    assignment.StudentId == studentId
                group allocation by allocation.StudentFeeAssignmentId into grouped
                select new
                {
                    AssignmentId = grouped.Key,
                    Amount = grouped.Sum(item => item.AllocatedAmount)
                })
            .ToDictionaryAsync(item => item.AssignmentId, item => item.Amount);
    }

    public async Task<List<FeeTransaction>>
        GetByStudentIdAsync(
            long studentId,
            long tenantId)
    {
        return await _context
            .FeeTransactions
            .Where(x =>
                x.StudentId == studentId &&
                x.TenantId == tenantId)
            .ToListAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _context
            .SaveChangesAsync();
    }
}