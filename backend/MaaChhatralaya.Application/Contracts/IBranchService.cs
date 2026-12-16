using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IBranchService
{
    Task CreateAsync(
        Branch branch);

    Task DeactivateAsync(long branchId);

    Task ReactivateAsync(long branchId);

    Task<Branch?> GetByIdAsync(
        long branchId);

    Task<List<Branch>> GetAllAsync();
}