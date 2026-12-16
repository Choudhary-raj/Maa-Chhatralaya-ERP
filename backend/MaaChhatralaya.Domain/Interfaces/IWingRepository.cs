using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

/// <summary>
/// Persistence for optional Wings. Every method is tenant-scoped (EF tenant filter
/// plus an explicit tenant id). No business rules or permissions live here.
/// </summary>
public interface IWingRepository
{
    /// <summary>Inserts the wing. A duplicate normalized name or code in the
    /// branch throws the matching <c>StructureDuplicates</c> condition.</summary>
    Task AddAsync(Wing wing);

    /// <summary>Wing by id in the tenant; when <paramref name="branchId"/> is
    /// given the wing must also belong to that branch.</summary>
    Task<Wing?> GetByIdAsync(
        long wingId,
        long tenantId,
        long? branchId = null);

    /// <summary>Locks the wing row (FOR UPDATE) and returns an untracked copy.</summary>
    Task<Wing?> GetByIdForUpdateAsync(
        long wingId,
        long tenantId);

    Task<List<Wing>> ListByBranchAsync(
        long tenantId,
        long branchId,
        bool includeInactive = false);

    /// <summary>True when any wing (active or inactive: inactive wings reserve
    /// their name) in the branch has <paramref name="normalizedName"/>.</summary>
    Task<bool> NameExistsAsync(
        long tenantId,
        long branchId,
        string normalizedName,
        long? excludingWingId = null);

    /// <summary>True when any wing in the branch has <paramref name="wingCode"/>.
    /// A null or empty code never conflicts.</summary>
    Task<bool> WingCodeExistsAsync(
        long tenantId,
        long branchId,
        string? wingCode,
        long? excludingWingId = null);

    /// <summary>Updates name and code of the wing in its own tenant and branch.
    /// Returns false when no such wing exists.</summary>
    Task<bool> UpdateAsync(
        Wing wing,
        long tenantId);

    /// <summary>Sets IsActive = false. Returns true only when the state changed.</summary>
    Task<bool> DeactivateAsync(
        long wingId,
        long tenantId);

    /// <summary>Sets IsActive = true. Returns true only when the state changed.</summary>
    Task<bool> ReactivateAsync(
        long wingId,
        long tenantId);

    /// <summary>Number of active floors under the wing (D2 deactivation block).</summary>
    Task<int> CountActiveFloorsAsync(
        long wingId,
        long tenantId);

    /// <summary>Number of active wings in the branch (branch deactivation block).</summary>
    Task<int> CountActiveByBranchAsync(
        long branchId,
        long tenantId);
}
