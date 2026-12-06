namespace MaaChhatralaya.Application.Contracts;

public interface IBedAllocationService
{
    Task AllocateBedAsync(
        long tenantId,
        long studentId,
        long bedId);

    Task CheckoutAsync(
        long tenantId,
        long studentId);
}