namespace MaaChhatralaya.Application.Contracts;

public interface IBedAllocationService
{
    Task AllocateBedAsync(
        long studentId,
        long bedId);

    Task CheckoutAsync(
        long studentId);
}