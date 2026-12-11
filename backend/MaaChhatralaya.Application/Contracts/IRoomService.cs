using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IRoomService
{
    Task CreateAsync(Room room);

    Task<Room?> GetByIdAsync(
        long roomId);

    Task<List<Room>> GetByBranchAsync(
        long branchId);

    Task<List<Room>> GetAllAsync();

    Task UpdateAsync(Room room);

    Task DeactivateAsync(Room room);
}