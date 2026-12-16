using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class FeeBalanceRepository : IFeeBalanceRepository
{
    private readonly HostelDbContext _context;

    public FeeBalanceRepository(HostelDbContext context)
    {
        _context = context;
    }

    public Task<List<FeeBalanceEntry>> GetEntriesAsync(long tenantId, long? studentId)
    {
        var assignments = _context.StudentFeeAssignments
            .AsNoTracking()
            .Where(item => item.TenantId == tenantId &&
                (!studentId.HasValue || item.StudentId == studentId.Value))
            .Select(item => new FeeBalanceEntry
            {
                StudentId = item.StudentId,
                AssignmentId = item.Id,
                IsAssignment = true,
                Amount = item.AssignedAmount,
                AllocatedAmount = _context.PaymentAllocations
                    .Where(allocation => allocation.TenantId == tenantId &&
                        allocation.StudentFeeAssignmentId == item.Id)
                    .Sum(allocation => (decimal?)allocation.AllocatedAmount) ?? 0m,
                StatusOrVersion = (int)item.PayableStatus,
                InvalidAllocationLink = false
            });

        var payments = _context.FeeTransactions
            .AsNoTracking()
            .Where(item => item.TenantId == tenantId &&
                (!studentId.HasValue || item.StudentId == studentId.Value))
            .Select(item => new FeeBalanceEntry
            {
                StudentId = item.StudentId,
                AssignmentId = null,
                IsAssignment = false,
                Amount = item.Amount,
                AllocatedAmount = _context.PaymentAllocations
                    .Where(allocation => allocation.TenantId == tenantId &&
                        allocation.FeeTransactionId == item.Id)
                    .Sum(allocation => (decimal?)allocation.AllocatedAmount) ?? 0m,
                StatusOrVersion = item.AllocationVersion,
                InvalidAllocationLink = false
            });

        var invalidAllocations = _context.PaymentAllocations
            .AsNoTracking()
            .Where(allocation => allocation.TenantId == tenantId &&
                (!studentId.HasValue ||
                    _context.StudentFeeAssignments.Any(assignment =>
                        assignment.TenantId == tenantId &&
                        assignment.Id == allocation.StudentFeeAssignmentId &&
                        assignment.StudentId == studentId.Value) ||
                    _context.FeeTransactions.Any(payment =>
                        payment.TenantId == tenantId &&
                        payment.Id == allocation.FeeTransactionId &&
                        payment.StudentId == studentId.Value)) &&
                !_context.StudentFeeAssignments.Any(assignment =>
                    assignment.TenantId == tenantId &&
                    assignment.Id == allocation.StudentFeeAssignmentId &&
                    _context.FeeTransactions.Any(payment =>
                        payment.TenantId == tenantId &&
                        payment.Id == allocation.FeeTransactionId &&
                        payment.StudentId == assignment.StudentId)))
            .Select(allocation => new FeeBalanceEntry
            {
                StudentId = 0,
                AssignmentId = null,
                IsAssignment = false,
                Amount = 0m,
                AllocatedAmount = 0m,
                StatusOrVersion = null,
                InvalidAllocationLink = true
            });

        return assignments.Concat(payments).Concat(invalidAllocations).ToListAsync();
    }
}
