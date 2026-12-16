using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

/// <summary>
/// Persistence for optional Floors. A floor belongs to a branch and optionally to
/// a wing of the same branch. Every method is tenant-scoped (EF tenant filter
/// plus an explicit tenant id). No business rules or permissions live here.
/// </summary>
public interface IFloorRepository
{
    /// <summary>Inserts the floor. A duplicate number in the same scope
    /// (branch + wing, or branch without wing) throws the matching
    /// <c>StructureDuplicates</c> condition.</summary>
    Task AddAsync(Floor floor);

    /// <summary>Floor by id in the tenant; when <paramref name="branchId"/> is
    /// given the floor must also belong to that branch.</summary>
    Task<Floor?> GetByIdAsync(
        long floorId,
        long tenantId,
        long? branchId = null);

    /// <summary>Locks the floor row (FOR UPDATE) and returns an untracked copy.</summary>
    Task<Floor?> GetByIdForUpdateAsync(
        long floorId,
        long tenantId);

    /// <summary>All floors of the branch, with or without a wing.</summary>
    Task<List<Floor>> ListByBranchAsync(
        long tenantId,
        long branchId,
        bool includeInactive = false);

    /// <summary>Floors of the branch under <paramref name="wingId"/>; a null
    /// wing id lists the floors that have no wing.</summary>
    Task<List<Floor>> ListByWingAsync(
        long tenantId,
        long branchId,
        long? wingId,
        bool includeInactive = false);

    /// <summary>True when a floor (active or inactive) with the number exists in
    /// the scope (tenant, branch, wing) or (tenant, branch, no wing).</summary>
    Task<bool> FloorNumberExistsAsync(
        long tenantId,
        long branchId,
        long? wingId,
        int floorNumber,
        long? excludingFloorId = null);

    /// <summary>Updates number and name of the floor in its own tenant, branch
    /// and wing. Returns false when no such floor exists.</summary>
    Task<bool> UpdateAsync(
        Floor floor,
        long tenantId);

    /// <summary>Sets IsActive = false. Returns true only when the state changed.</summary>
    Task<bool> DeactivateAsync(
        long floorId,
        long tenantId);

    /// <summary>Sets IsActive = true. Returns true only when the state changed.</summary>
    Task<bool> ReactivateAsync(
        long floorId,
        long tenantId);

    /// <summary>Number of active rooms on the floor (D2 deactivation block).</summary>
    Task<int> CountActiveRoomsAsync(
        long floorId,
        long tenantId);

    /// <summary>Number of active floors in the branch, with or without a wing
    /// (branch deactivation block).</summary>
    Task<int> CountActiveByBranchAsync(
        long branchId,
        long tenantId);
}
