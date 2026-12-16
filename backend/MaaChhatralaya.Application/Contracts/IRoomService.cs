using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.ReadModels;

namespace MaaChhatralaya.Application.Contracts;

public interface IRoomService
{
    Task CreateAsync(Room room);

    Task<Room?> GetByIdAsync(
        long roomId);

    Task<List<Room>> GetByBranchAsync(
        long branchId,
        long? floorId = null,
        long? wingId = null);

    Task<List<Room>> GetAllAsync();

    Task<RoomStructureView?> GetStructureByIdAsync(long roomId);

    Task<List<RoomStructureView>> GetStructureByBranchAsync(
        long branchId,
        long? floorId = null,
        long? wingId = null);

    Task<List<RoomStructureView>> GetAllWithStructureAsync();

    Task AssignFloorAsync(long roomId, long? floorId);

    Task UpdateAsync(Room room);

    Task DeactivateAsync(Room room);
}