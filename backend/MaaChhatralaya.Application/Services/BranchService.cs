using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class BranchService : IBranchService
{
    private readonly IBranchRepository _branchRepository;

    private readonly ICurrentUserService _currentUserService;

    public BranchService(
        IBranchRepository branchRepository,
        ICurrentUserService currentUserService)
    {
        _branchRepository = branchRepository;
        _currentUserService = currentUserService;
    }

    public async Task CreateAsync(
        Branch branch)
    {
        branch.TenantId =
            _currentUserService.TenantId;

        branch.CreatedAt =
            DateTime.UtcNow;

        branch.IsActive = true;

        await _branchRepository
            .AddAsync(branch);
    }

    public async Task<Branch?> GetByIdAsync(
        long branchId)
    {
        return await _branchRepository
            .GetByIdAsync(
                branchId,
                _currentUserService.TenantId);
    }

    public async Task<List<Branch>> GetAllAsync()
    {
        return await _branchRepository
            .GetAllAsync(
                _currentUserService.TenantId);
    }
}