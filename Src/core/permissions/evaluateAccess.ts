import { MODULE_REQUIRED_PERMISSIONS } from '../../config/defaultRoles';
import { MODE_ENABLED_MODULES } from '../../config/modeMatrix';
import type { AppModuleId, BusinessMode } from '../../types/businessMode';
import type { PermissionKey, StaffMember } from '../../types/roles';
import type { TenantInfo } from '../../types/tenant';

export interface AccessEvaluation {
  allowed: boolean;
  reason?: string;
}

/** Checks if a top-level module is enabled for the tenant's selected Business Mode. */
export function isModuleEnabledInMode(moduleId: AppModuleId, mode: BusinessMode): boolean {
  return MODE_ENABLED_MODULES[mode].includes(moduleId);
}

/** Evaluates whether the active user can open a navigation module under the current mode. */
export function canAccessModule(
  user: StaffMember,
  moduleId: AppModuleId,
  mode: BusinessMode
): AccessEvaluation {
  if (!isModuleEnabledInMode(moduleId, mode)) {
    return { allowed: false, reason: `Module "${moduleId}" is hidden in ${mode} mode.` };
  }

  const required = MODULE_REQUIRED_PERMISSIONS[moduleId];
  if (required === 'ANY') {
    return { allowed: true };
  }

  const hasAny = required.some((perm) => user.permissions[perm]);
  return hasAny
    ? { allowed: true }
    : { allowed: false, reason: 'Missing required role/checkbox permission.' };
}

/** Evaluates an individual permission checkbox against user rights and branch/floor scope. */
export function hasPermission(
  user: StaffMember,
  permission: PermissionKey,
  context?: { branchId?: string; buildingId?: string; floorId?: string; routeId?: string }
): AccessEvaluation {
  if (!user.permissions[permission]) {
    return { allowed: false, reason: `Permission "${permission}" is unchecked.` };
  }

  if (context?.branchId && user.scope.branchIds !== 'ALL') {
    if (!user.scope.branchIds.includes(context.branchId)) {
      return { allowed: false, reason: 'Outside assigned branch scope.' };
    }
  }

  if (context?.floorId && user.scope.floorAssignments.length > 0) {
    const floorMatch = user.scope.floorAssignments.some(
      (fa) =>
        (!context.branchId || fa.branchId === context.branchId) &&
        (!context.buildingId || fa.buildingId === context.buildingId) &&
        fa.floorIds.includes(context.floorId!)
    );
    if (!floorMatch) {
      return { allowed: false, reason: 'Restricted by floor-wise assignment.' };
    }
  }

  if (context?.routeId && user.scope.routeIds.length > 0) {
    if (!user.scope.routeIds.includes(context.routeId)) {
      return { allowed: false, reason: 'Outside assigned delivery route.' };
    }
  }

  return { allowed: true };
}

/** Checks whether a user can view a given floor in a branch/building. */
export function canAccessFloor(
  user: StaffMember,
  branchId: string,
  buildingId: string,
  floorId: string
): boolean {
  if (user.scope.branchIds !== 'ALL' && !user.scope.branchIds.includes(branchId)) {
    return false;
  }
  if (user.scope.floorAssignments.length === 0) {
    return true;
  }
  return user.scope.floorAssignments.some(
    (fa) =>
      fa.branchId === branchId &&
      fa.buildingId === buildingId &&
      fa.floorIds.includes(floorId)
  );
}

/** Evaluates Super Admin visibility under Full / Masked / Approval privacy modes. */
export function evaluateSuperAdminTenantAccess(tenant: TenantInfo): {
  canInspect: boolean;
  masked: boolean;
  requiresApproval: boolean;
} {
  if (tenant.privacyMode === 'FULL') {
    return { canInspect: true, masked: false, requiresApproval: false };
  }
  if (tenant.privacyMode === 'MASKED') {
    return { canInspect: true, masked: true, requiresApproval: false };
  }
  return {
    canInspect: tenant.ownerApprovalGranted,
    masked: false,
    requiresApproval: !tenant.ownerApprovalGranted,
  };
}
