using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class FeeBalanceService : IFeeBalanceService
{
    private readonly IFeeBalanceRepository _repository;

    public FeeBalanceService(IFeeBalanceRepository repository)
    {
        _repository = repository;
    }

    public decimal CalculateOutstanding(decimal assignedAmount, decimal allocatedAmount)
    {
        if (assignedAmount < 0 || allocatedAmount < 0 || allocatedAmount > assignedAmount)
        {
            throw new BusinessRuleException("A fee assignment has an invalid allocated balance.");
        }

        return assignedAmount - allocatedAmount;
    }

    public async Task<List<StudentFeeBalance>> GetBalancesAsync(long tenantId, long? studentId = null)
    {
        if (tenantId <= 0)
        {
            throw new BusinessRuleException("The authenticated user does not have a valid tenant context.");
        }

        var entries = await _repository.GetEntriesAsync(tenantId, studentId);
        var balances = new Dictionary<long, StudentFeeBalance>();
        foreach (var entry in entries)
        {
            if (entry.InvalidAllocationLink)
            {
                throw new BusinessRuleException("A payment allocation has invalid tenant or student references.");
            }

            if (!balances.TryGetValue(entry.StudentId, out var balance))
            {
                balance = new StudentFeeBalance { StudentId = entry.StudentId };
                balances.Add(entry.StudentId, balance);
            }

            if (entry.IsAssignment)
            {
                var outstanding = CalculateOutstanding(entry.Amount, entry.AllocatedAmount);
                switch (entry.StatusOrVersion)
                {
                    case (int)FeeAssignmentPayableStatus.Payable:
                        if (entry.AssignmentId is not > 0)
                        {
                            throw new BusinessRuleException("A fee assignment has an invalid identifier.");
                        }
                        balance.AssignedAmount += entry.Amount;
                        balance.AllocatedAmount += entry.AllocatedAmount;
                        balance.OutstandingAmount += outstanding;
                        balance.PayableAssignments.Add(new AssignmentFeeBalance(entry.AssignmentId.Value, outstanding));
                        break;
                    case (int)FeeAssignmentPayableStatus.Unknown:
                        balance.UnknownLegacyAmount += entry.Amount;
                        balance.UnknownAssignmentCount++;
                        break;
                    case (int)FeeAssignmentPayableStatus.Waived:
                    case (int)FeeAssignmentPayableStatus.WrittenOff:
                    case (int)FeeAssignmentPayableStatus.Cancelled:
                        break;
                    default:
                        throw new BusinessRuleException("A fee assignment has an invalid payable status.");
                }
            }
            else
            {
                if (entry.Amount < 0 || entry.AllocatedAmount < 0 ||
                    entry.AllocatedAmount > entry.Amount)
                {
                    throw new BusinessRuleException("A fee payment has an invalid allocated balance.");
                }

                balance.TotalPayments += entry.Amount;
                if (entry.StatusOrVersion is null)
                {
                    if (entry.AllocatedAmount != 0)
                    {
                        throw new BusinessRuleException("A legacy payment has unexpected allocations.");
                    }
                    balance.LegacyPaymentAmount += entry.Amount;
                }
                else if (entry.StatusOrVersion == 1)
                {
                    balance.UnallocatedCredit += entry.Amount - entry.AllocatedAmount;
                }
                else
                {
                    throw new BusinessRuleException("A fee payment has an unsupported allocation version.");
                }
            }
        }

        return balances.Values.OrderBy(item => item.StudentId).ToList();
    }
}
