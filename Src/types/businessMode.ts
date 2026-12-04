/** Selectable SaaS business modes from PRD Point 01. */
export type BusinessMode = 'ONLY_HOSTEL' | 'ONLY_MESS' | 'COMBINED';

/** Top-level navigation and feature-gate module identifiers. */
export type AppModuleId =
  | 'sandbox_overview'
  | 'super_admin_tenants'
  | 'staff_roles'
  | 'owner_pnl'
  | 'rooms_beds'
  | 'admissions_fees'
  | 'attendance_gatepass'
  | 'mess_kitchen'
  | 'delivery_routes'
  | 'parent_portal';

export interface BusinessModeMeta {
  id: BusinessMode;
  label: string;
  shortTag: string;
  description: string;
}
