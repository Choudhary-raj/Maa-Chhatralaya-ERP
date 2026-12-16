using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Domain.ReadModels;

namespace MaaChhatralaya.Application.Services;

public class RoomService : IRoomService
{
    private readonly IRoomRepository _roomRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IFloorRepository _floorRepository;
    private readonly IAuditLogService _auditLogService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;

    public RoomService(
        IRoomRepository roomRepository,
        IBranchRepository branchRepository,
        IFloorRepository floorRepository,
        IAuditLogService auditLogService,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService)
    {
        _roomRepository = roomRepository;
        _branchRepository = branchRepository;
        _floorRepository = floorRepository;
        _auditLogService = auditLogService;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
    }

    public async Task CreateAsync(
        Room room)
    {
        room.TenantId =
            _currentUserService.TenantId;

        if (room.TenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        if (await _branchRepository.GetByIdAsync(
                room.BranchId, room.TenantId) is null)
        {
            throw new NotFoundException("Branch not found.");
        }

        room.CreatedAt =
            DateTime.UtcNow;

        room.IsActive = true;

        await _roomRepository
            .AddAsync(room);
    }

    public async Task<Room?> GetByIdAsync(
        long roomId)
    {
        return await _roomRepository
            .GetByIdAsync(
                roomId,
                _currentUserService.TenantId);
    }

    public async Task<List<Room>> GetByBranchAsync(
        long branchId,
        long? floorId = null,
        long? wingId = null)
    {
        return await _roomRepository
            .GetByBranchAsync(
                branchId,
                _currentUserService.TenantId,
                floorId,
                wingId);
    }

    public Task<RoomStructureView?> GetStructureByIdAsync(long roomId) =>
        _roomRepository.GetStructureByIdAsync(
            roomId,
            _currentUserService.TenantId);

    public Task<List<RoomStructureView>> GetStructureByBranchAsync(
        long branchId,
        long? floorId = null,
        long? wingId = null) =>
        _roomRepository.GetStructureByBranchAsync(
            branchId,
            _currentUserService.TenantId,
            floorId,
            wingId);

    public Task<List<RoomStructureView>> GetAllWithStructureAsync() =>
        _roomRepository.GetAllWithStructureAsync(
            _currentUserService.TenantId);

    public async Task AssignFloorAsync(long roomId, long? floorId)
    {
        var tenantId = _currentUserService.TenantId;
        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var room = await _roomRepository.GetByIdAsync(roomId, tenantId)
                ?? throw new NotFoundException("Room not found.");

            if (floorId is long requestedFloorId)
            {
                // Lock the target floor row (order Floor -> Room, a suffix of
                // Branch -> Wing -> Floor -> Room). Floor deactivation holds the
                // same lock while it counts active rooms, so a room cannot be
                // placed on a floor that is being deactivated.
                var floor = await _floorRepository.GetByIdForUpdateAsync(
                    requestedFloorId,
                    tenantId);

                if (floor is null || floor.BranchId != room.BranchId)
                {
                    throw new NotFoundException("Floor not found.");
                }

                if (!floor.IsActive)
                {
                    throw new BusinessRuleException("Floor is inactive.");
                }
            }

            if (room.FloorId == floorId)
            {
                return;
            }

            var previousFloorId = room.FloorId;
            if (!await _roomRepository.AssignFloorAsync(
                    roomId,
                    tenantId,
                    floorId))
            {
                throw new NotFoundException("Room not found.");
            }

            var previous = previousFloorId?.ToString() ?? "none";
            var next = floorId?.ToString() ?? "none";
            await _auditLogService.LogAsync(
                "Room",
                "AssignFloor",
                "Room",
                roomId,
                $"Room floor assignment changed from {previous} to {next}.");
        });
    }

    public async Task<List<Room>> GetAllAsync()
    {
        return await _roomRepository
            .GetAllAsync(
                _currentUserService.TenantId);
    }

    public async Task UpdateAsync(Room room)
    {
        await _roomRepository.UpdateAsync(room);
    }

    public async Task DeactivateAsync(Room room)
    {
        await _roomRepository.DeactivateAsync(room);
    }

}