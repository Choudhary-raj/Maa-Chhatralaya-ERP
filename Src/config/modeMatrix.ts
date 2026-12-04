import type { AppModuleId, BusinessMode, BusinessModeMeta } from '../types/businessMode';
import type { SidebarNavItem } from '../types/roles';

export const BUSINESS_MODES: BusinessModeMeta[] = [
  {
    id: 'ONLY_HOSTEL',
    label: 'Only Hostel',
    shortTag: 'Hostel Residents',
    description: 'Sirf hostel residents ke rooms/beds, attendance, gate-pass aur dining; external tiffin/delivery hidden.',
  },
  {
    id: 'ONLY_MESS',
    label: 'Only Mess / Tiffin',
    shortTag: 'Mess & Tiffin',
    description: 'Sirf mess plans, lunch location headcount, tiffin delivery aur ration; room/bed aur gate-pass hidden.',
  },
  {
    id: 'COMBINED',
    label: 'Combined (Hostel + Mess)',
    shortTag: 'Unified Suite',
    description: 'Hostel + External Mess unified dashboard, P&L, aur Mess-Only ↔ Resident upgrade support.',
  },
];

/** Modules active in each Business Mode. */
export const MODE_ENABLED_MODULES: Record<BusinessMode, AppModuleId[]> = {
  ONLY_HOSTEL: [
    'sandbox_overview',
    'super_admin_tenants',
    'staff_roles',
    'owner_pnl',
    'rooms_beds',
    'admissions_fees',
    'attendance_gatepass',
    'mess_kitchen',
    'parent_portal',
  ],
  ONLY_MESS: [
    'sandbox_overview',
    'super_admin_tenants',
    'staff_roles',
    'owner_pnl',
    'admissions_fees',
    'mess_kitchen',
    'delivery_routes',
    'parent_portal',
  ],
  COMBINED: [
    'sandbox_overview',
    'super_admin_tenants',
    'staff_roles',
    'owner_pnl',
    'rooms_beds',
    'admissions_fees',
    'attendance_gatepass',
    'mess_kitchen',
    'delivery_routes',
    'parent_portal',
  ],
};

export const SIDEBAR_NAV_ITEMS: SidebarNavItem[] = [
  { id: 'sandbox_overview', label: 'Access & Mode Overview' },
  { id: 'super_admin_tenants', label: 'SaaS Tenants & Privacy', badge: 'SaaS' },
  { id: 'staff_roles', label: 'Staff & Custom Roles', badge: 'Point 01' },
  { id: 'owner_pnl', label: 'Owner P&L & Approvals', badge: 'Finance' },
  { id: 'rooms_beds', label: 'Rooms & Floor Map', badge: 'Hostel' },
  { id: 'admissions_fees', label: 'Admissions & Fee/PDC' },
  { id: 'attendance_gatepass', label: 'Attendance & Gate Pass', badge: 'Hostel' },
  { id: 'mess_kitchen', label: 'Mess, Meal & Ration', badge: 'Kitchen' },
  { id: 'delivery_routes', label: 'Tiffin Delivery Routes', badge: 'Runner' },
  { id: 'parent_portal', label: 'Parent / Student Portal', badge: 'Portal' },
];
