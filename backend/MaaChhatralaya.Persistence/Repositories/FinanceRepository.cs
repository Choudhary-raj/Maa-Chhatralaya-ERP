using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public class FinanceRepository
    : IFinanceRepository
{
    private readonly HostelDbContext _context;

    public FinanceRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task<decimal>
        GetPaidAmountAsync(
            long studentId,
            long tenantId)
    {
        return await _context
            .FeeTransactions
            .Where(x =>
                x.StudentId == studentId &&
                x.TenantId == tenantId)
            .SumAsync(x => x.Amount);
    }
}