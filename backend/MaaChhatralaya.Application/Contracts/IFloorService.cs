using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

/// <summary>
/// Lifecycle of optional Floors. A floor belongs to a branch and optionally to a wing
/// of the same branch. Every operation is scoped to the current user's tenant; the
/// tenant is never taken from the caller. Authorization (structure.* permissions) is
/// enforced by the API layer, not here. Missing or other-tenant entities raise
/// NotFoundException (404); rule violations raise BusinessRuleException (409).
/// </summary>
public interface IFloorService
{
    /// <summary>Creates an active floor under an active branch and, when
    /// <paramref name="wingId"/> is given, an active wing of that branch.</summary>
    Task<Floor> CreateAsync(
        long branchId,
        long? wingId,
        int floorNumber,
        string floorName);

    /// <summary>Changes number and/or name (never the branch or wing). No change, no audit.</summary>
    Task<Floor> UpdateAsync(
        long floorId,
        int floorNumber,
        string floorName);

    /// <summary>Idempotent; blocked while the floor has active rooms.</summary>
    Task DeactivateAsync(long floorId);

    /// <summary>Idempotent; requires an active branch and, for a floor in a wing, an active wing.</summary>
    Task ReactivateAsync(long floorId);

    Task<Floor?> GetByIdAsync(long floorId);

    /// <summary>All floors of a branch of the tenant, with or without a wing.</summary>
    Task<List<Floor>> ListByBranchAsync(
        long branchId,
        bool includeInactive = false);

    /// <summary>Floors of the branch under <paramref name="wingId"/>; a null wing id
    /// lists the floors of the branch that have no wing.</summary>
    Task<List<Floor>> ListByWingAsync(
        long branchId,
        long? wingId,
        bool includeInactive = false);
}
