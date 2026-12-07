using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IFeeTransactionService
{
    Task PayFeeAsync(
        long tenantId,
        long studentId,
        decimal amount,
        string paymentMode,
        string remarks);

    Task<List<FeeTransaction>>
        GetByStudentIdAsync(
            long studentId);
}