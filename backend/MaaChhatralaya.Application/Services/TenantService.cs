using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class TenantService : ITenantService
{
    private readonly ITenantRepository _tenantRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IUnitOfWork _unitOfWork;

    public TenantService(
        ITenantRepository tenantRepository,
        ICurrentUserService currentUserService,
        ISubscriptionService subscriptionService,
        IUnitOfWork unitOfWork)
    {
        _tenantRepository = tenantRepository;
        _currentUserService = currentUserService;
        _subscriptionService = subscriptionService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Tenant?> GetByIdAsync(long tenantId)
    {
        return await _tenantRepository
            .GetByIdAsync(tenantId);
    }

    public async Task<IEnumerable<Tenant>> GetAllAsync()
    {
        return await _tenantRepository
            .GetAllAsync();
    }

    public async Task CreateAsync(Tenant tenant)
    {
        var nowUtc = DateTime.UtcNow;
        tenant.CreatedAt = nowUtc;
        tenant.UpdatedAt = nowUtc;
        tenant.IsActive = true;

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await _tenantRepository.AddAsync(tenant);
            await _subscriptionService.CreateInitialTrialAsync(
                tenant.TenantId,
                _currentUserService.UserId);
        });
    }
}