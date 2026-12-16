using MaaChhatralaya.Domain.Enums;

namespace MaaChhatralaya.Domain.Entities;

public class StudentFeeAssignment
{
    public long Id { get; set; }

    public long TenantId { get; set; }

    public long StudentId { get; set; }

    public long FeeStructureId { get; set; }

    public decimal AssignedAmount { get; set; }

    public DateTime EffectiveFrom { get; set; }

    public bool IsActive { get; set; }

    public FeeAssignmentPayableStatus PayableStatus { get; set; } =
        FeeAssignmentPayableStatus.Payable;

    public DateTime DueDate { get; set; }

    public DateTime? ReminderSentAt { get; set; }
    public long CreatedByUserId { get; set; }

}