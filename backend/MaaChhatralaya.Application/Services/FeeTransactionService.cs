using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class FeeTransactionService
    : IFeeTransactionService
{
    private readonly IFeeTransactionRepository _repository;

    private readonly IStudentRepository _studentRepository;

    public FeeTransactionService(
        IFeeTransactionRepository repository,
        IStudentRepository studentRepository)
    {
        _repository = repository;
        _studentRepository = studentRepository;
    }

    public async Task PayFeeAsync(
        long tenantId,
        long studentId,
        decimal amount,
        string paymentMode,
        string remarks)
    {
        var student =
            await _studentRepository
                .GetByIdAsync(
                    studentId,
                    tenantId);

        if (student is null)
        {
            throw new Exception(
                "Student not found.");
        }

        var transaction =
            new FeeTransaction
            {
                TenantId = tenantId,
                StudentId = studentId,
                Amount = amount,
                PaymentDate = DateTime.UtcNow,
                PaymentMode = paymentMode,
                Remarks = remarks,
                CreatedAt = DateTime.UtcNow
            };

        await _repository
            .AddAsync(transaction);

        await _repository
            .SaveChangesAsync();
    }
}