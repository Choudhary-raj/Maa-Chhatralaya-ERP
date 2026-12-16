using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

public sealed class BalanceTransferRepository : IBalanceTransferRepository
{
    private readonly HostelDbContext _context;

    public BalanceTransferRepository(HostelDbContext context) => _context = context;

    public async Task LockIdempotencyKeyAsync(long tenantId, string key)
    {
        await _context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, {tenantId}));");
    }

    public Task<BalanceTransfer?> GetByKeyAsync(long tenantId, string key) =>
        _context.BalanceTransfers.AsNoTracking()
            .SingleOrDefaultAsync(item => item.TenantId == tenantId && item.IdempotencyKey == key);

    public Task<List<BalanceTransferLine>> GetLinesAsync(long tenantId, long transferId) =>
        _context.BalanceTransferLines.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.BalanceTransferId == transferId)
            .OrderBy(item => item.Id).ToListAsync();

    public Task<Dictionary<long, long>> GetOriginalOwnersAsync(long tenantId, long? studentId = null) =>
        (from ownership in _context.AssignmentOwnerships.AsNoTracking()
         join assignment in _context.StudentFeeAssignments.AsNoTracking()
             on new { ownership.TenantId, Id = ownership.StudentFeeAssignmentId }
             equals new { assignment.TenantId, assignment.Id }
         where ownership.TenantId == tenantId && (!studentId.HasValue || assignment.StudentId == studentId.Value)
         select ownership)
        .ToDictionaryAsync(item => item.StudentFeeAssignmentId, item => item.BranchId);

    public Task<List<OwnershipChange>> GetOwnershipChangesAsync(long tenantId, long? studentId = null) =>
        (from line in _context.BalanceTransferLines.AsNoTracking()
         join transfer in _context.BalanceTransfers.AsNoTracking()
             on new { line.TenantId, Id = line.BalanceTransferId }
             equals new { transfer.TenantId, transfer.Id }
         join assignment in _context.StudentFeeAssignments.AsNoTracking()
             on new { line.TenantId, Id = line.StudentFeeAssignmentId }
             equals new { assignment.TenantId, assignment.Id }
         where transfer.TenantId == tenantId && (!studentId.HasValue || transfer.StudentId == studentId.Value)
         orderby transfer.Id, line.Id
         select new OwnershipChange
         {
             AssignmentId = line.StudentFeeAssignmentId,
             StudentId = transfer.StudentId,
             AssignmentStudentId = assignment.StudentId,
             SourceBranchId = transfer.SourceBranchId,
             DestinationBranchId = transfer.DestinationBranchId
         }).ToListAsync();

    public async Task AddAsync(BalanceTransfer transfer) => await _context.BalanceTransfers.AddAsync(transfer);
    public async Task AddLinesAsync(IEnumerable<BalanceTransferLine> lines) =>
        await _context.BalanceTransferLines.AddRangeAsync(lines);
    public async Task SaveChangesAsync() => await _context.SaveChangesAsync();
}
