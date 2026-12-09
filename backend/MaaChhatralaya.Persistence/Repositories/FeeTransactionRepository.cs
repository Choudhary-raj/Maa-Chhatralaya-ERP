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