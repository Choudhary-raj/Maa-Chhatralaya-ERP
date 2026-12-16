using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class FinanceService
    : IFinanceService
{
    private readonly IFeeBalanceService _balanceService;
    private readonly IStudentRepository _studentRepository;
    private readonly ICurrentUserService _currentUserService;

    public FinanceService(
        IFeeBalanceService balanceService,
        IStudentRepository studentRepository,
        ICurrentUserService currentUserService)
    {
        _balanceService = balanceService;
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

        var balances = await _balanceService.GetBalancesAsync(tenantId, studentId);
        var balance = balances.SingleOrDefault() ?? new StudentFeeBalance { StudentId = studentId };

        return new StudentLedgerDto
        {
            StudentId = studentId,
            TotalFee = balance.AssignedAmount,
            PaidAmount = balance.TotalPayments,
            PendingAmount = balance.OutstandingAmount,
            AllocatedAmount = balance.AllocatedAmount,
            UnknownLegacyAmount = balance.UnknownLegacyAmount,
            UnknownAssignmentCount = balance.UnknownAssignmentCount,
            UnallocatedCredit = balance.UnallocatedCredit,
            LegacyPaymentAmount = balance.LegacyPaymentAmount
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