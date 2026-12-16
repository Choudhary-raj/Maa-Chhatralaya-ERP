using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Common;

public static class FinancialOwnership
{
    public static void ApplyHistory(Dictionary<long, long> owners, IEnumerable<OwnershipChange> changes)
    {
        foreach (var change in changes)
        {
            if (change.StudentId != change.AssignmentStudentId ||
                !owners.TryGetValue(change.AssignmentId, out var owner) || owner != change.SourceBranchId)
            {
                throw new BusinessRuleException("A balance transfer has inconsistent ownership history.");
            }
            owners[change.AssignmentId] = change.DestinationBranchId;
        }
    }
}
