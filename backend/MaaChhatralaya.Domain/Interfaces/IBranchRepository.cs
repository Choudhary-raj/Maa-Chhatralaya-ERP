using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IBranchRepository
{
    Task AddAsync(Branch branch);

    Task<bool> MainBranchExistsAsync(
        long hostelId,
        long tenantId);

    Task<Branch?> GetByIdAsync(
        long branchId,
        long tenantId);

    Task<Branch?> GetByIdForUpdateAsync(
        long branchId,
        long tenantId);

    Task<bool> HasOtherActiveBranchAsync(
        long hostelId,
        long tenantId,
        long excludingBranchId);

    Task<bool> DeactivateAsync(
        long branchId,
        long tenantId);

    Task<bool> ReactivateAsync(
        long branchId,
        long tenantId);

    Task<int> CountInactiveByHostelAsync(
        long hostelId,
        long tenantId);

    Task<List<Branch>> GetAllAsync(
        long tenantId);

    Task<List<long>> DeactivateActiveByHostelAsync(
        long hostelId,
        long tenantId);

    /// <summary>Locks every branch of the hostel (active and inactive) in
    /// ascending BranchId order and returns their ids. Callers hold the hostel
    /// row lock first (Hostel -> Branch).</summary>
    Task<List<long>> LockByHostelAsync(
        long hostelId,
        long tenantId);
}