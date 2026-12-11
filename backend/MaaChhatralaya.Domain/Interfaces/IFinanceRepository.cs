namespace MaaChhatralaya.Domain.Interfaces;

public interface IFinanceRepository
{
    Task<decimal> GetPaidAmountAsync(
        long studentId,
        long tenantId);
}