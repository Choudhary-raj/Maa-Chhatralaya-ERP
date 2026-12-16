using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public sealed class OwnershipChange
{
    public long AssignmentId { get; set; }
    public long StudentId { get; set; }
    public long AssignmentStudentId { get; set; }
    public long SourceBranchId { get; set; }
    public long DestinationBranchId { get; set; }
}

public interface IBalanceTransferRepository
{
    Task LockIdempotencyKeyAsync(long tenantId, string key);
    Task<BalanceTransfer?> GetByKeyAsync(long tenantId, string key);
    Task<List<BalanceTransferLine>> GetLinesAsync(long tenantId, long transferId);
    Task<Dictionary<long, long>> GetOriginalOwnersAsync(long tenantId, long? studentId = null);
    Task<List<OwnershipChange>> GetOwnershipChangesAsync(long tenantId, long? studentId = null);
    Task AddAsync(BalanceTransfer transfer);
    Task AddLinesAsync(IEnumerable<BalanceTransferLine> lines);
    Task SaveChangesAsync();
}
