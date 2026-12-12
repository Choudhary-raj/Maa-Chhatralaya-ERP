using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IRecoveryCaseRepository
{
    Task AddAsync(
        RecoveryCase recoveryCase);

    Task<List<RecoveryCase>>
        GetAllAsync(
            long tenantId);
    Task<RecoveryCase?>
        GetByIdAsync(
            long id,
            long tenantId);

    Task<List<RecoveryCase>> GetDueForReminderAsync(
        DateTime dateUtc,
        long tenantId);

    Task<bool> TryClaimReminderAsync(
        long recoveryCaseId,
        long tenantId,
        DateTime dateUtc,
        DateTime reminderSentAtUtc);

    Task SaveChangesAsync();
}