namespace MaaChhatralaya.Application.Contracts;

public sealed record AssignmentFeeBalance(long AssignmentId, decimal OutstandingAmount);

public sealed class StudentFeeBalance
{
    public long StudentId { get; init; }
    public decimal AssignedAmount { get; set; }
    public decimal AllocatedAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public decimal UnknownLegacyAmount { get; set; }
    public int UnknownAssignmentCount { get; set; }
    public decimal UnallocatedCredit { get; set; }
    public decimal LegacyPaymentAmount { get; set; }
    public decimal TotalPayments { get; set; }
    public List<AssignmentFeeBalance> PayableAssignments { get; } = new();
}

public interface IFeeBalanceService
{
    Task<List<StudentFeeBalance>> GetBalancesAsync(long tenantId, long? studentId = null);
    decimal CalculateOutstanding(decimal assignedAmount, decimal allocatedAmount);
}
