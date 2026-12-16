namespace MaaChhatralaya.Domain.Entities;

public sealed class AssignmentOwnership
{
    public long Id { get; set; }
    public long TenantId { get; set; }
    public long StudentFeeAssignmentId { get; set; }
    public long BranchId { get; set; }
    public DateTime CreatedAt { get; set; }
    public long CreatedByUserId { get; set; }
}
