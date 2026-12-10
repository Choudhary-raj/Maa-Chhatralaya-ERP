using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class HostelService : IHostelService
{
    private readonly IHostelRepository _hostelRepository;
    private readonly ISubscriptionService _subscriptionService;
    private readonly ICurrentUserService _currentUserService;

    public HostelService(
        IHostelRepository hostelRepository,
        ISubscriptionService subscriptionService,
        ICurrentUserService currentUserService)
    {
        _hostelRepository = hostelRepository;
        _subscriptionService = subscriptionService;
        _currentUserService = currentUserService;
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
            .GetAllAsync(GetTenantId());
    }

    public async Task<Hostel?> GetByIdAsync(
        long hostelId)
    {
        return await _hostelRepository
            .GetByIdAsync(hostelId, GetTenantId());
    }

    public async Task UpdateAsync(
        Hostel hostel)
    {
        if (!await _hostelRepository.UpdateAsync(hostel, GetTenantId()))
        {
            throw new NotFoundException("Hostel not found.");
        }
    }

    public async Task DeactivateAsync(
        Hostel hostel)
    {
        if (!await _hostelRepository.DeactivateAsync(
                hostel.HostelId, GetTenantId()))
        {
            throw new NotFoundException("Hostel not found.");
        }
    }

    private long GetTenantId()
    {
        var tenantId = _currentUserService.TenantId;
        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
                "The authenticated user does not have a valid tenant context.");
        }

        return tenantId;
    }
}