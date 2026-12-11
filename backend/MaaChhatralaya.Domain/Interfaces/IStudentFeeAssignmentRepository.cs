using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IStudentFeeAssignmentRepository
{
    Task AddAsync(
        StudentFeeAssignment assignment);

    Task<StudentFeeAssignment?>
        GetActiveByStudentIdAsync(
            long studentId,
            long tenantId);

    Task SaveChangesAsync();

    Task<List<StudentFeeAssignment>>
        GetAllActiveAsync(long tenantId);

    Task<List<StudentFeeAssignment>>
        GetDueForReminderAsync(DateTime asOfDateUtc);
}
