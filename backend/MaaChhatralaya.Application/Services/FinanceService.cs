using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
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
    private readonly IStudentRepository _studentRepository;
    private readonly ICurrentUserService _currentUserService;

    public FinanceService(
        IFinanceRepository financeRepository,
        IFeeStructureRepository feeStructureRepository,
        IStudentRepository studentRepository,
        ICurrentUserService currentUserService)
    {
        _financeRepository =
            financeRepository;

        _feeStructureRepository =
            feeStructureRepository;

        _studentRepository = studentRepository;
        _currentUserService = currentUserService;
    }

    public async Task<StudentLedgerDto>
        GetStudentLedgerAsync(
            long studentId)
    {
        var tenantId = GetTenantId();
        var student =
            await _studentRepository.GetByIdAsync(
                studentId,
                tenantId);

        if (student is null)
        {
            throw new NotFoundException(
                "Student not found.");
        }

        var paidAmount =
            await _financeRepository
                .GetPaidAmountAsync(
                    studentId,
                    tenantId);

        var feeStructure =
            await _feeStructureRepository
                .GetActiveAsync(
                    tenantId);

        if (feeStructure is null)
        {
            throw new NotFoundException(
                "Active fee structure not found.");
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

    private long GetTenantId()
    {
        var tenantId = _currentUserService.TenantId;

        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        return tenantId;
    }
}