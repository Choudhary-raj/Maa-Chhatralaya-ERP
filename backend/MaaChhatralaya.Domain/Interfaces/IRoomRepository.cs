using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.ReadModels;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IRoomRepository
{
    Task AddAsync(Room room);

    Task<Room?> GetByIdAsync(
        long roomId,
        long tenantId);

    Task<List<Room>> GetByBranchAsync(
        long branchId,
        long tenantId,
        long? floorId = null,
        long? wingId = null);

    Task<List<Room>> GetAllAsync(
        long tenantId);

    Task<RoomStructureView?> GetStructureByIdAsync(
        long roomId,
        long tenantId);

    Task<List<RoomStructureView>> GetStructureByBranchAsync(
        long branchId,
        long tenantId,
        long? floorId = null,
        long? wingId = null);

    Task<List<RoomStructureView>> GetAllWithStructureAsync(
        long tenantId);

    Task<bool> AssignFloorAsync(
        long roomId,
        long tenantId,
        long? floorId);

    Task UpdateAsync(Room room);

    Task DeactivateAsync(Room room);
}