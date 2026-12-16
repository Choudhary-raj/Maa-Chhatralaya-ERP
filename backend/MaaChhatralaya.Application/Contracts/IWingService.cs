using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

/// <summary>
/// Lifecycle of optional Wings (Branch -> Wing -> Floor -> Room). Every operation is
/// scoped to the current user's tenant; the tenant is never taken from the caller.
/// Authorization (structure.* permissions) is enforced by the API layer, not here.
/// Missing or other-tenant entities raise NotFoundException (404); rule violations
/// (inactive parent, active children, duplicates) raise BusinessRuleException (409).
/// </summary>
public interface IWingService
{
    /// <summary>Creates an active wing under an active branch of the tenant.</summary>
    Task<Wing> CreateAsync(
        long branchId,
        string wingName,
        string? wingCode);

    /// <summary>Renames the wing and/or changes its code. No change, no audit.</summary>
    Task<Wing> UpdateAsync(
        long wingId,
        string wingName,
        string? wingCode);

    /// <summary>Idempotent; blocked while the wing has active floors.</summary>
    Task DeactivateAsync(long wingId);

    /// <summary>Idempotent; requires an active parent branch.</summary>
    Task ReactivateAsync(long wingId);

    Task<Wing?> GetByIdAsync(long wingId);

    /// <summary>Wings of a branch of the tenant (404 when the branch is not in the tenant).</summary>
    Task<List<Wing>> ListByBranchAsync(
        long branchId,
        bool includeInactive = false);
}
