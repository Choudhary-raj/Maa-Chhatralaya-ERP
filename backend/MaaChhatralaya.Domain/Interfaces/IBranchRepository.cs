using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IBranchRepository
{
    Task AddAsync(Branch branch);

    Task<Branch?> GetByIdAsync(
        long branchId,
        long tenantId);

    Task<List<Branch>> GetAllAsync(
        long tenantId);
}