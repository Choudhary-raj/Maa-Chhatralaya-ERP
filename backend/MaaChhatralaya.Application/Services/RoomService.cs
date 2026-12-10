using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class RoomService : IRoomService
{
    private readonly IRoomRepository _roomRepository;
    private readonly IBranchRepository _branchRepository;

    private readonly ICurrentUserService _currentUserService;

    public RoomService(
        IRoomRepository roomRepository,
        IBranchRepository branchRepository,
        ICurrentUserService currentUserService)
    {
        _roomRepository = roomRepository;
        _branchRepository = branchRepository;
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
        long branchId)
    {
        return await _roomRepository
            .GetByBranchAsync(
                branchId,
                _currentUserService.TenantId);
    }

public async Task<List<Room>> GetAllAsync()
{
    return await _roomRepository
        .GetAllAsync(
            _currentUserService.TenantId);
}

public async Task UpdateAsync(
    Room room)
{
    await _roomRepository
        .UpdateAsync(room);
}

public async Task DeactivateAsync(
    Room room)
{
    await _roomRepository
        .DeactivateAsync(room);
}

}