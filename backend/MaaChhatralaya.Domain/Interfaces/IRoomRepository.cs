using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IRoomRepository
{
    Task AddAsync(Room room);

    Task<Room?> GetByIdAsync(
        long roomId,
        long tenantId);

    Task<List<Room>> GetByBranchAsync(
        long branchId,
        long tenantId);

    Task<List<Room>> GetAllAsync(
        long tenantId);

    Task UpdateAsync(Room room);

    Task DeactivateAsync(Room room);
}