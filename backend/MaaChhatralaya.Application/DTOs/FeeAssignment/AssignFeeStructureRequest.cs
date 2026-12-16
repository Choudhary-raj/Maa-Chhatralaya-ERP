using System.ComponentModel.DataAnnotations;

namespace MaaChhatralaya.Application.DTOs.FeeAssignment;

public sealed class AssignFeeStructureRequest
{
    public long StudentId { get; set; }

    public long FeeStructureId { get; set; }

    [Range(typeof(long), "1", "9223372036854775807")]
    public long BranchId { get; set; }

    public decimal AssignedAmount { get; set; }

    public DateTime DueDate { get; set; }
}
