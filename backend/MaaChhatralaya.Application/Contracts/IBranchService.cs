using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IBranchService
{
    Task CreateAsync(
        Branch branch);

    Task<Branch?> GetByIdAsync(
        long branchId);

    Task<List<Branch>> GetAllAsync();
}