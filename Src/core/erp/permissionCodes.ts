/**
 * Permission codes that exist in the backend (backend/MaaChhatralaya.Application/Common/PermissionCodes.cs).
 * The ERP navigation may only reference codes from this list: no invented permissions. This list does not
 * GRANT anything; the signed-in user's effective permissions come from GET /api/rbac/me/permissions, and the
 * backend authorizes every request.
 */
export const BACKEND_PERMISSION_CODES = [
  'finance.balance-transfer',
  'finance.reporting.read',
  'rbac.roles.manage',
  'attendance.mark',
  'attendance.view',
  'attendance.correct',
  'attendance.correction.view',
  'staff.view',
  'student.view',
  'structure.view',
  'structure.wing.create',
  'structure.wing.update',
  'structure.wing.deactivate',
  'structure.wing.reactivate',
  'structure.floor.create',
  'structure.floor.update',
  'structure.floor.deactivate',
  'structure.floor.reactivate',
  'structure.room.assign-floor',
] as const;

export type BackendPermissionCode = (typeof BACKEND_PERMISSION_CODES)[number];
