namespace MaaChhatralaya.Domain.Interfaces;

public sealed class FeeBalanceEntry
{
    public long StudentId { get; set; }
    public long? AssignmentId { get; set; }
    public bool IsAssignment { get; set; }
    public decimal Amount { get; set; }
    public decimal AllocatedAmount { get; set; }
    public int? StatusOrVersion { get; set; }
    public bool InvalidAllocationLink { get; set; }
}

public interface IFeeBalanceRepository
{
    Task<List<FeeBalanceEntry>> GetEntriesAsync(long tenantId, long? studentId);
}
