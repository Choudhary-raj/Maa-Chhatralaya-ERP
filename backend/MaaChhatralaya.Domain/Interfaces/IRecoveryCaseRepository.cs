using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IRecoveryCaseRepository
{
    Task AddAsync(
        RecoveryCase recoveryCase);

    Task<List<RecoveryCase>>
        GetAllAsync(
            long tenantId);
    
    Task<List<RecoveryCase>>
    GetAllAsync();


    Task<RecoveryCase?>
        GetByIdAsync(
            long id,
            long tenantId);

    Task SaveChangesAsync();
}