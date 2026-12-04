import type { AppModuleId, BusinessMode } from './businessMode';

export type BaseRoleId =
  | 'SUPER_ADMIN'
  | 'OWNER_ADMIN'
  | 'WARDEN_MANAGER'
  | 'MESS_INCHARGE'
  | 'DELIVERY_STAFF'
  | 'PARENT_STUDENT';

/** Granular checkbox permissions used by the Dynamic Staff & Custom Role Manager. */
export type PermissionKey =
  | 'admissions.manage'
  | 'rooms.allocate'
  | 'attendance.mark'
  | 'gatepass.approve'
  | 'fees.collect_cash'
  | 'fees.view_bank'
  | 'fees.approve_discount'
  | 'records.delete'
  | 'pnl.view'
  | 'mess.meal_counts'
  | 'mess.ration_stock'
  | 'delivery.route_update'
  | 'portal.view_self'
  | 'staff.manage_roles'
  | 'saas.manage_tenants';

export interface PermissionDefinition {
  key: PermissionKey;
  group: 'Operations' | 'Fees & Finance' | 'Mess & Delivery' | 'Admin & SaaS';
  label: string;
  description: string;
  /** Modes where this permission is relevant; empty/undefined means all modes. */
  relevantModes?: BusinessMode[];
  /** Restricted actions highlighted in UI (e.g. P&L, Bank, Delete). */
  sensitive?: boolean;
}

export interface FloorAssignment {
  branchId: string;
  buildingId: string;
  floorIds: string[];
}

export interface StaffScope {
  /** 'ALL' or specific branch IDs. */
  branchIds: string[] | 'ALL';
  /** Empty means all floors in permitted branches; non-empty restricts to listed floors. */
  floorAssignments: FloorAssignment[];
  /** Delivery route restriction for Runners. */
  routeIds: string[];
}

export type StaffStatus = 'ACTIVE' | 'EXITED_LOCKED';

export interface StaffPayroll {
  monthlySalary: number;
  attendanceDays: number;
  advanceTaken: number;
  deduction: number;
}

export interface StaffMember {
  id: string;
  name: string;
  title: string;
  baseRole: BaseRoleId;
  customRoleName?: string;
  phone: string;
  status: StaffStatus;
  handoverToStaffId?: string;
  handoverNote?: string;
  payroll: StaffPayroll;
  permissions: Record<PermissionKey, boolean>;
  scope: StaffScope;
}

export interface SidebarNavItem {
  id: AppModuleId;
  label: string;
  badge?: string;
}
