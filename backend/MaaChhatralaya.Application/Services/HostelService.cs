using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class HostelService : IHostelService
{
    private readonly IHostelRepository _hostelRepository;
    private readonly ISubscriptionService _subscriptionService;

    public HostelService(
        IHostelRepository hostelRepository,
        ISubscriptionService subscriptionService)
    {
        _hostelRepository = hostelRepository;
        _subscriptionService = subscriptionService;
    }

    public async Task CreateAsync(
        Hostel hostel)
    {
        await _subscriptionService.ExecuteCreateWithinQuotaAsync(
            hostel.TenantId,
            SubscriptionQuota.Hostels,
            () => _hostelRepository.AddAsync(hostel));
    }

    public async Task<List<Hostel>> GetAllAsync()
    {
        return await _hostelRepository
            .GetAllAsync();
    }
    public async Task<Hostel?> GetByIdAsync(
    long hostelId)
{
    return await _hostelRepository
        .GetByIdAsync(hostelId);
}

public async Task UpdateAsync(
    Hostel hostel)
{
    await _hostelRepository
        .UpdateAsync(hostel);
}

public async Task DeactivateAsync(
    Hostel hostel)
{
    await _hostelRepository
        .DeactivateAsync(hostel);
}

}