namespace MaaChhatralaya.Application.DTOs.FeeAssignment;

public sealed class AssignFeeStructureRequest
{
    public long StudentId { get; set; }

    public long FeeStructureId { get; set; }

    public decimal AssignedAmount { get; set; }

    public DateTime DueDate { get; set; }
}