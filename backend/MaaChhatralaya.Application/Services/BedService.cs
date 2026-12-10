using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class BedService : IBedService
{
    private readonly IBedRepository _bedRepository;
    private readonly IRoomRepository _roomRepository;

    private readonly ICurrentUserService _currentUserService;
    private readonly ISubscriptionService _subscriptionService;

    public BedService(
        IBedRepository bedRepository,
        IRoomRepository roomRepository,
        ICurrentUserService currentUserService,
        ISubscriptionService subscriptionService)
    {
        _bedRepository = bedRepository;
        _roomRepository = roomRepository;
        _currentUserService = currentUserService;
        _subscriptionService = subscriptionService;
    }

    public async Task CreateAsync(
        Bed bed)
    {
        bed.TenantId =
            _currentUserService.TenantId;

        if (bed.TenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        if (await _roomRepository.GetByIdAsync(
                bed.RoomId, bed.TenantId) is null)
        {
            throw new NotFoundException("Room not found.");
        }

        bed.IsOccupied = false;
        bed.IsActive = true;
        bed.CreatedAt = DateTime.UtcNow;

        await _subscriptionService.ExecuteCreateWithinQuotaAsync(
            bed.TenantId,
            SubscriptionQuota.ActiveBeds,
            async () =>
            {
                await _bedRepository.AddAsync(bed);
                await _bedRepository.SaveChangesAsync();
            });
    }

    public async Task<Bed?> GetByIdAsync(
        long bedId)
    {
        return await _bedRepository.GetByIdAsync(
            bedId,
            _currentUserService.TenantId);
    }

    public async Task<List<Bed>> GetByRoomAsync(
        long roomId)
    {
        return await _bedRepository.GetByRoomAsync(
            roomId,
            _currentUserService.TenantId);
    }

    public async Task<List<Bed>> GetAllAsync()
{
    return await _bedRepository
        .GetAllAsync(
            _currentUserService.TenantId);
}

public async Task UpdateAsync(
    Bed bed)
{
    await _bedRepository
        .UpdateAsync(bed);

    await _bedRepository
        .SaveChangesAsync();
}

public async Task DeactivateAsync(
    Bed bed)
{
    await _bedRepository
        .DeactivateAsync(bed);

    await _bedRepository
        .SaveChangesAsync();
}

}