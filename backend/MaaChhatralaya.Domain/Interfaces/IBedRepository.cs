using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IBedRepository
{
    Task AddAsync(Bed bed);

    Task<Bed?> GetByIdAsync(
        long bedId,
        long tenantId);

    Task<List<Bed>> GetByRoomAsync(
        long roomId,
        long tenantId);

    Task<List<Bed>> GetAllAsync(
        long tenantId);

    Task UpdateAsync(Bed bed);

    Task DeactivateAsync(Bed bed);

    Task SaveChangesAsync();
}