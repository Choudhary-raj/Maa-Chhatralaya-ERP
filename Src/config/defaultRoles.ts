import type { AppModuleId } from '../types/businessMode';
import type { BaseRoleId, PermissionKey } from '../types/roles';

const ALL_FALSE: Record<PermissionKey, boolean> = {
  'admissions.manage': false,
  'rooms.allocate': false,
  'attendance.mark': false,
  'gatepass.approve': false,
  'fees.collect_cash': false,
  'fees.view_bank': false,
  'fees.approve_discount': false,
  'records.delete': false,
  'pnl.view': false,
  'mess.meal_counts': false,
  'mess.ration_stock': false,
  'delivery.route_update': false,
  'portal.view_self': false,
  'staff.manage_roles': false,
  'saas.manage_tenants': false,
};

export function buildPermissions(enabled: PermissionKey[]): Record<PermissionKey, boolean> {
  const map = { ...ALL_FALSE };
  for (const key of enabled) {
    map[key] = true;
  }
  return map;
}

export const ROLE_DISPLAY_NAMES: Record<BaseRoleId, string> = {
  SUPER_ADMIN: 'Super Admin (SaaS)',
  OWNER_ADMIN: 'Hostel Owner / Admin',
  WARDEN_MANAGER: 'Warden / Manager',
  MESS_INCHARGE: 'Mess / Kitchen Incharge',
  DELIVERY_STAFF: 'Delivery Staff (Runner)',
  PARENT_STUDENT: 'Parent / Student Portal',
};

export const DEFAULT_ROLE_PERMISSIONS: Record<BaseRoleId, Record<PermissionKey, boolean>> = {
  SUPER_ADMIN: buildPermissions(['saas.manage_tenants']),
  OWNER_ADMIN: buildPermissions([
    'admissions.manage',
    'rooms.allocate',
    'attendance.mark',
    'gatepass.approve',
    'fees.collect_cash',
    'fees.view_bank',
    'fees.approve_discount',
    'records.delete',
    'pnl.view',
    'mess.meal_counts',
    'mess.ration_stock',
    'delivery.route_update',
    'staff.manage_roles',
  ]),
  WARDEN_MANAGER: buildPermissions([
    'admissions.manage',
    'rooms.allocate',
    'attendance.mark',
    'gatepass.approve',
    'fees.collect_cash',
  ]),
  MESS_INCHARGE: buildPermissions(['mess.meal_counts', 'mess.ration_stock']),
  DELIVERY_STAFF: buildPermissions(['delivery.route_update']),
  PARENT_STUDENT: buildPermissions(['portal.view_self']),
};

/** Maps each sidebar module to the permission keys that grant access to it. */
export const MODULE_REQUIRED_PERMISSIONS: Record<AppModuleId, PermissionKey[] | 'ANY'> = {
  sandbox_overview: 'ANY',
  super_admin_tenants: ['saas.manage_tenants'],
  staff_roles: ['staff.manage_roles'],
  owner_pnl: ['pnl.view', 'fees.view_bank', 'fees.approve_discount'],
  rooms_beds: ['rooms.allocate'],
  admissions_fees: ['admissions.manage', 'fees.collect_cash', 'fees.approve_discount'],
  attendance_gatepass: ['attendance.mark', 'gatepass.approve'],
  mess_kitchen: ['mess.meal_counts', 'mess.ration_stock'],
  delivery_routes: ['delivery.route_update'],
  parent_portal: ['portal.view_self'],
};
