using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class FinanceService
    : IFinanceService
{
    private readonly IFinanceRepository
        _financeRepository;

    private readonly IFeeStructureRepository
        _feeStructureRepository;

    public FinanceService(
        IFinanceRepository financeRepository,
        IFeeStructureRepository feeStructureRepository)
    {
        _financeRepository =
            financeRepository;

        _feeStructureRepository =
            feeStructureRepository;
    }

    public async Task<StudentLedgerDto>
        GetStudentLedgerAsync(
            long studentId)
    {
        var paidAmount =
            await _financeRepository
                .GetPaidAmountAsync(
                    studentId);

        var feeStructure =
            await _feeStructureRepository
                .GetActiveAsync();

        if (feeStructure is null)
        {
            throw new Exception(
                "Fee structure not found.");
        }

        var totalFee =
            feeStructure.HostelFee +
            feeStructure.MessFee +
            feeStructure.SecurityFee;

        return new StudentLedgerDto
        {
            StudentId = studentId,
            TotalFee = totalFee,
            PaidAmount = paidAmount,
            PendingAmount =
                totalFee - paidAmount
        };
    }
}