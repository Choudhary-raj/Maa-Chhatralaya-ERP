using MaaChhatralaya.Application.DTOs.Students;

namespace MaaChhatralaya.Application.Contracts;

public interface IBedAllocationService
{
    Task AllocateBedAsync(
        long studentId,
        long bedId);

    Task CheckoutAsync(
        long studentId);

    Task<StudentAllocationHistoryResponse> GetHistoryAsync(long studentId);
}