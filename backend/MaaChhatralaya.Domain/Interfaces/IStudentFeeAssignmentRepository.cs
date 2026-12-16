using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IStudentFeeAssignmentRepository
{
    Task AddAsync(
        StudentFeeAssignment assignment);

    Task<List<StudentFeeAssignment>> GetPayableByStudentOrderedAsync(
        long studentId, long tenantId);

    Task<StudentFeeAssignment?>
        GetActiveByStudentIdAsync(
            long studentId,
            long tenantId);

    Task SaveChangesAsync();

    Task<List<StudentFeeAssignment>>
        GetAllActiveAsync(long tenantId);

    Task<List<StudentFeeAssignment>>
        GetDueForReminderAsync(
            DateTime asOfDateUtc,
            long tenantId);

    Task<bool> TryClaimReminderAsync(
        long assignmentId,
        long tenantId,
        DateTime asOfDateUtc,
        DateTime reminderSentAtUtc);
}
