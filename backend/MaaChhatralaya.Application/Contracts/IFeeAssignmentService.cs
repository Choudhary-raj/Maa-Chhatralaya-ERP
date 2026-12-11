using MaaChhatralaya.Application.DTOs.FeeAssignment;

namespace MaaChhatralaya.Application.Contracts;

public interface IFeeAssignmentService
{
    Task AssignAsync(
        AssignFeeStructureRequest request);
}