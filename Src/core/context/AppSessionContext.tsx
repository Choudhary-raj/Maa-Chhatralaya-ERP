import { createContext, useContext, useMemo, useState, type ReactNode } from 'react';
import { ROLE_DISPLAY_NAMES } from '../../config/defaultRoles';
import {
  MOCK_AUDIT_LOGS,
  MOCK_INITIAL_LEAVE_ALERTS,
  MOCK_OWNER_APPROVALS,
  MOCK_ROUTE_DELIVERIES,
  MOCK_STUDENTS,
} from '../../mock/operations.mock';
import { MOCK_STAFF } from '../../mock/staff.mock';
import { MOCK_TENANTS } from '../../mock/tenants.mock';
import type { AppModuleId, BusinessMode } from '../../types/businessMode';
import type {
  AuditCategory,
  AuditLogEntry,
  AuditScope,
  LunchLocation,
  MealSelection,
  OwnerApprovalItem,
  ParentLeaveAlert,
  RouteDeliveryState,
  StudentMealRecord,
} from '../../types/operations';
import type { FloorAssignment, PermissionKey, StaffMember } from '../../types/roles';
import type {
  PrivacyMode,
  SaasFeatureToggles,
  SetupPreset,
  SubscriptionPlan,
  TenantInfo,
} from '../../types/tenant';

interface AppSessionContextValue {
  tenants: TenantInfo[];
  activeTenant: TenantInfo;
  setActiveTenantId: (tenantId: string) => void;
  inspectTenantDataAsSuperAdmin: (tenantId: string, reasonNote?: string) => void;
  setBusinessMode: (mode: BusinessMode) => void;
  setTenantPlan: (tenantId: string, plan: SubscriptionPlan) => void;
  setTenantPrivacyMode: (tenantId: string, privacyMode: PrivacyMode) => void;
  toggleOwnerApproval: (tenantId: string) => void;
  applySetupPreset: (preset: SetupPreset) => void;
  toggleSaasFeature: (feature: keyof Omit<SaasFeatureToggles, 'setupPreset'>) => void;
  activeBranchId: string | 'ALL';
  setActiveBranchId: (branchId: string | 'ALL') => void;
  staffList: StaffMember[];
  activeUser: StaffMember;
  setActiveUserId: (userId: string) => void;
  toggleStaffPermission: (staffId: string, key: PermissionKey) => void;
  updateStaffFloorAssignment: (
    staffId: string,
    assignment: FloorAssignment,
    restrictToFloors: boolean
  ) => void;
  updateStaffBranches: (staffId: string, branchIds: string[] | 'ALL') => void;
  addCustomStaffMember: (member: StaffMember) => void;
  activeModule: AppModuleId;
  setActiveModule: (moduleId: AppModuleId) => void;
  students: StudentMealRecord[];
  toggleOnlyStay: (studentId: string) => void;
  toggleStudentMeal: (studentId: string, mealKey: keyof Omit<MealSelection, 'onlyStay'>) => void;
  setStudentLunchLocation: (studentId: string, location: LunchLocation) => void;
  toggleStudentLeave: (
    studentId: string,
    overrides?: { outTime?: string; leaveDate?: string; expectedReturnDate?: string; notes?: string }
  ) => void;
  leaveAlerts: ParentLeaveAlert[];
  routeDeliveries: RouteDeliveryState[];
  confirmRouteDelivery: (routeId: string) => void;
  adjustEmptyContainerReturn: (routeId: string, delta: number) => void;
  ownerApprovals: OwnerApprovalItem[];
  processOwnerApproval: (approvalId: string, reasonNote?: string) => void;
  auditLogs: AuditLogEntry[];
  overrideReason: string;
  setOverrideReason: (reason: string) => void;
}

const AppSessionContext = createContext<AppSessionContextValue | null>(null);

function currentTimeLabel(): string {
  return new Date().toLocaleTimeString('en-IN', { hour: '2-digit', minute: '2-digit' });
}

export function AppSessionProvider({ children }: { children: ReactNode }) {
  const [tenants, setTenants] = useState<TenantInfo[]>(MOCK_TENANTS);
  const [activeTenantId, setActiveTenantIdState] = useState<string>(MOCK_TENANTS[0].id);
  const [activeBranchId, setActiveBranchId] = useState<string | 'ALL'>('ALL');
  const [staffList, setStaffList] = useState<StaffMember[]>(MOCK_STAFF);
  const [activeUserId, setActiveUserIdState] = useState<string>(MOCK_STAFF[1].id);
  const [activeModule, setActiveModule] = useState<AppModuleId>('staff_roles');
  const [students, setStudents] = useState<StudentMealRecord[]>(MOCK_STUDENTS);
  const [leaveAlerts, setLeaveAlerts] = useState<ParentLeaveAlert[]>(MOCK_INITIAL_LEAVE_ALERTS);
  const [routeDeliveries, setRouteDeliveries] =
    useState<RouteDeliveryState[]>(MOCK_ROUTE_DELIVERIES);
  const [ownerApprovals, setOwnerApprovals] =
    useState<OwnerApprovalItem[]>(MOCK_OWNER_APPROVALS);
  const [auditLogs, setAuditLogs] = useState<AuditLogEntry[]>(MOCK_AUDIT_LOGS);
  const [overrideReason, setOverrideReason] = useState<string>('');

  const activeTenant = useMemo(
    () => tenants.find((t) => t.id === activeTenantId) ?? tenants[0],
    [tenants, activeTenantId]
  );

  const activeUser = useMemo(
    () => staffList.find((s) => s.id === activeUserId) ?? staffList[0],
    [staffList, activeUserId]
  );

  const appendAudit = (
    category: AuditCategory,
    summary: string,
    explicitReason?: string,
    actorOverride?: StaffMember,
    tenantIdOverride?: string
  ) => {
    const actor = actorOverride ?? activeUser;
    const scope: AuditScope =
      actor.baseRole === 'SUPER_ADMIN' ? 'PLATFORM_SUPER_ADMIN' : 'TENANT';
    const reasonText = (explicitReason ?? overrideReason).trim();
    const entry: AuditLogEntry = {
      id: `aud-${Date.now()}-${Math.random().toString(36).slice(2, 6)}`,
      timestamp: currentTimeLabel(),
      scope,
      tenantId: tenantIdOverride ?? activeTenant.id,
      actorName: actor.name,
      actorRole: actor.customRoleName ?? ROLE_DISPLAY_NAMES[actor.baseRole],
      category,
      summary,
      reason: reasonText || undefined,
    };
    setAuditLogs((prev) => [entry, ...prev]);
    if (explicitReason === undefined && overrideReason.trim()) {
      setOverrideReason('');
    }
  };

  const setActiveUserId = (userId: string) => {
    setActiveUserIdState(userId);
    const nextUser = staffList.find((s) => s.id === userId);
    if (nextUser?.baseRole === 'SUPER_ADMIN') {
      appendAudit(
        'SUPPORT_ACCESS',
        `Super Admin (${nextUser.name}) switched into Platform Control View`,
        'Super Admin login / session active',
        nextUser
      );
    }
  };

  const setActiveTenantId = (tenantId: string) => {
    setActiveTenantIdState(tenantId);
    setActiveBranchId('ALL');
  };

  const inspectTenantDataAsSuperAdmin = (tenantId: string, reasonNote?: string) => {
    const target = tenants.find((t) => t.id === tenantId);
    setActiveTenantIdState(tenantId);
    setActiveBranchId('ALL');
    if (activeUser.baseRole === 'SUPER_ADMIN' && target) {
      appendAudit(
        'SUPPORT_ACCESS',
        `Inspected tenant data: ${target.name} (Privacy: ${target.privacyMode})`,
        reasonNote ?? overrideReason,
        activeUser,
        target.id
      );
      if (!reasonNote && overrideReason.trim()) {
        setOverrideReason('');
      }
    }
  };

  const setBusinessMode = (mode: BusinessMode) => {
    setTenants((prev) =>
      prev.map((t) => (t.id === activeTenant.id ? { ...t, businessMode: mode } : t))
    );
    appendAudit('SAAS_TOGGLE', `${activeTenant.name} business mode changed to ${mode}`);
  };

  const setTenantPlan = (tenantId: string, plan: SubscriptionPlan) => {
    const target = tenants.find((t) => t.id === tenantId);
    setTenants((prev) => prev.map((t) => (t.id === tenantId ? { ...t, plan } : t)));
    appendAudit(
      'SAAS_TOGGLE',
      `${target?.name ?? tenantId} SaaS plan changed to ${plan}`,
      undefined,
      activeUser,
      tenantId
    );
  };

  const setTenantPrivacyMode = (tenantId: string, privacyMode: PrivacyMode) => {
    const target = tenants.find((t) => t.id === tenantId);
    setTenants((prev) =>
      prev.map((t) =>
        t.id === tenantId
          ? {
              ...t,
              privacyMode,
              ownerApprovalGranted: privacyMode === 'FULL' ? true : t.ownerApprovalGranted,
            }
          : t
      )
    );
    appendAudit(
      'PRIVACY',
      `${target?.name ?? tenantId} privacy mode set to ${privacyMode}`,
      undefined,
      activeUser,
      tenantId
    );
  };

  const toggleOwnerApproval = (tenantId: string) => {
    const target = tenants.find((t) => t.id === tenantId);
    const nextState = !(target?.ownerApprovalGranted ?? false);
    setTenants((prev) =>
      prev.map((t) => (t.id === tenantId ? { ...t, ownerApprovalGranted: nextState } : t))
    );
    appendAudit(
      'PRIVACY',
      `Owner support approval ${nextState ? 'GRANTED' : 'REVOKED'} for ${target?.name ?? tenantId}`,
      undefined,
      activeUser,
      tenantId
    );
  };

  const applySetupPreset = (preset: SetupPreset) => {
    const presetConfig: Record<SetupPreset, SaasFeatureToggles> = {
      HOSTEL: {
        setupPreset: 'HOSTEL',
        strictGatePass: true,
        immediateLeaveAlert: true,
        lunchContainerDelivery: true,
      },
      PG: {
        setupPreset: 'PG',
        strictGatePass: false,
        immediateLeaveAlert: false,
        lunchContainerDelivery: true,
      },
      COLLEGE: {
        setupPreset: 'COLLEGE',
        strictGatePass: false,
        immediateLeaveAlert: true,
        lunchContainerDelivery: false,
      },
    };
    setTenants((prev) =>
      prev.map((t) =>
        t.id === activeTenant.id ? { ...t, saasFeatures: presetConfig[preset] } : t
      )
    );
    appendAudit('SAAS_TOGGLE', `Applied ${preset} setup preset for ${activeTenant.name}`);
  };

  const toggleSaasFeature = (feature: keyof Omit<SaasFeatureToggles, 'setupPreset'>) => {
    const nextValue = !activeTenant.saasFeatures[feature];
    setTenants((prev) =>
      prev.map((t) =>
        t.id === activeTenant.id
          ? { ...t, saasFeatures: { ...t.saasFeatures, [feature]: nextValue } }
          : t
      )
    );
    appendAudit('SAAS_TOGGLE', `Toggled ${feature} -> ${nextValue ? 'ON' : 'OFF'}`);
  };

  const toggleStaffPermission = (staffId: string, key: PermissionKey) => {
    const target = staffList.find((m) => m.id === staffId);
    const nextVal = !(target?.permissions[key] ?? false);
    setStaffList((prev) =>
      prev.map((member) =>
        member.id === staffId
          ? { ...member, permissions: { ...member.permissions, [key]: nextVal } }
          : member
      )
    );
    appendAudit(
      'PERMISSION',
      `${target?.name ?? staffId}: "${key}" ${nextVal ? 'ENABLED' : 'DISABLED'}`
    );
  };

  const updateStaffFloorAssignment = (
    staffId: string,
    assignment: FloorAssignment,
    restrictToFloors: boolean
  ) => {
    const target = staffList.find((m) => m.id === staffId);
    setStaffList((prev) =>
      prev.map((member) => {
        if (member.id !== staffId) return member;
        if (!restrictToFloors) {
          return { ...member, scope: { ...member.scope, floorAssignments: [] } };
        }
        const filtered = member.scope.floorAssignments.filter(
          (fa) => !(fa.branchId === assignment.branchId && fa.buildingId === assignment.buildingId)
        );
        return {
          ...member,
          scope: {
            ...member.scope,
            floorAssignments: assignment.floorIds.length > 0 ? [...filtered, assignment] : filtered,
          },
        };
      })
    );
    appendAudit(
      'SCOPE',
      restrictToFloors
        ? `${target?.name ?? staffId}: floor assignment updated (${assignment.floorIds.join(', ') || 'none'})`
        : `${target?.name ?? staffId}: floor scope reset to All Floors`
    );
  };

  const updateStaffBranches = (staffId: string, branchIds: string[] | 'ALL') => {
    const target = staffList.find((m) => m.id === staffId);
    setStaffList((prev) =>
      prev.map((member) =>
        member.id === staffId ? { ...member, scope: { ...member.scope, branchIds } } : member
      )
    );
    appendAudit(
      'SCOPE',
      `${target?.name ?? staffId}: branch scope set to ${
        branchIds === 'ALL' ? 'ALL Branches' : branchIds.join(', ')
      }`
    );
  };

  const addCustomStaffMember = (member: StaffMember) => {
    setStaffList((prev) => [...prev, member]);
    appendAudit('PERMISSION', `Created custom staff role: ${member.name} (${member.title})`);
  };

  const toggleOnlyStay = (studentId: string) => {
    const target = students.find((s) => s.id === studentId);
    if (!target) return;
    const nextOnlyStay = !target.meals.onlyStay;
    setStudents((prev) =>
      prev.map((s) =>
        s.id === studentId
          ? {
              ...s,
              meals: nextOnlyStay
                ? { onlyStay: true, breakfast: false, lunch: false, snacks: false, dinner: false }
                : { onlyStay: false, breakfast: true, lunch: true, snacks: false, dinner: true },
            }
          : s
      )
    );
    appendAudit(
      'MEAL',
      `${target.name}: switched to ${nextOnlyStay ? 'Only Stay (0 meals)' : 'Active Meal Plan'}`
    );
  };

  const toggleStudentMeal = (
    studentId: string,
    mealKey: keyof Omit<MealSelection, 'onlyStay'>
  ) => {
    const target = students.find((s) => s.id === studentId);
    if (!target || target.meals.onlyStay) return;
    const nextVal = !target.meals[mealKey];
    setStudents((prev) =>
      prev.map((s) =>
        s.id === studentId ? { ...s, meals: { ...s.meals, [mealKey]: nextVal } } : s
      )
    );
    appendAudit('MEAL', `${target.name}: ${mealKey} ${nextVal ? 'ON' : 'OFF'}`);
  };

  const setStudentLunchLocation = (studentId: string, location: LunchLocation) => {
    const target = students.find((s) => s.id === studentId);
    if (!target) return;
    setStudents((prev) =>
      prev.map((s) => (s.id === studentId ? { ...s, lunchLocation: location } : s))
    );
    appendAudit('MEAL', `${target.name}: lunch location -> ${location}`);
  };

  const toggleStudentLeave = (
    studentId: string,
    overrides?: { outTime?: string; leaveDate?: string; expectedReturnDate?: string; notes?: string }
  ) => {
    const target = students.find((s) => s.id === studentId);
    if (!target) return;
    const nextOnLeave = !target.leave.onLeave;
    const nextLeave = {
      ...target.leave,
      ...overrides,
      onLeave: nextOnLeave,
    };
    setStudents((prev) =>
      prev.map((s) => (s.id === studentId ? { ...s, leave: nextLeave } : s))
    );

    if (nextOnLeave) {
      const alertEntry: ParentLeaveAlert = {
        id: `alert-${Date.now()}`,
        studentId: target.id,
        studentName: target.name,
        outTime: nextLeave.outTime,
        leaveDate: nextLeave.leaveDate,
        expectedReturnDate: nextLeave.expectedReturnDate,
        notes: nextLeave.notes,
        dispatchedAt: currentTimeLabel(),
        alertStatus: activeTenant.saasFeatures.immediateLeaveAlert
          ? 'SENT_REALTIME'
          : 'SKIPPED_SETTING_OFF',
      };
      setLeaveAlerts((prev) => [alertEntry, ...prev]);
      appendAudit(
        'LEAVE',
        `${target.name} marked ON LEAVE (Out ${nextLeave.outTime}, Return ${nextLeave.expectedReturnDate}) — meals auto-deducted`,
        nextLeave.notes || overrideReason
      );
    } else {
      appendAudit('LEAVE', `${target.name} returned from leave — meals restored`);
    }
  };

  const confirmRouteDelivery = (routeId: string) => {
    const target = routeDeliveries.find((r) => r.routeId === routeId);
    if (!target) return;
    const deliveredAt = currentTimeLabel();
    setRouteDeliveries((prev) =>
      prev.map((r) =>
        r.routeId === routeId ? { ...r, delivered: true, deliveredAt } : r
      )
    );
    appendAudit('DELIVERY', `Confirmed lunch delivery for ${target.routeName} at ${deliveredAt}`);
  };

  const adjustEmptyContainerReturn = (routeId: string, delta: number) => {
    const target = routeDeliveries.find((r) => r.routeId === routeId);
    if (!target) return;
    const activeCount = students.filter(
      (s) =>
        !s.leave.onLeave &&
        !s.meals.onlyStay &&
        s.meals.lunch &&
        s.routeId === routeId
    ).length;
    const maxCap = Math.max(activeCount, target.dispatchedCount);
    const nextCount = Math.max(0, Math.min(maxCap, target.emptyReturnedCount + delta));
    setRouteDeliveries((prev) =>
      prev.map((r) =>
        r.routeId === routeId ? { ...r, emptyReturnedCount: nextCount } : r
      )
    );
    appendAudit(
      'DELIVERY',
      `${target.routeName}: empty containers returned updated to ${nextCount}/${maxCap}`
    );
  };

  const processOwnerApproval = (approvalId: string, reasonNote?: string) => {
    const item = ownerApprovals.find((a) => a.id === approvalId);
    if (!item || item.status !== 'PENDING') return;
    const nextStatus = item.kind === 'PDC_PENALTY_WAIVER' ? 'WAIVED' : 'APPROVED';
    setOwnerApprovals((prev) =>
      prev.map((a) => (a.id === approvalId ? { ...a, status: nextStatus } : a))
    );
    appendAudit(
      'PENALTY_RULE',
      `${nextStatus}: ${item.title} (₹${item.amount.toLocaleString('en-IN')})`,
      reasonNote
    );
  };

  return (
    <AppSessionContext.Provider
      value={{
        tenants,
        activeTenant,
        setActiveTenantId,
        inspectTenantDataAsSuperAdmin,
        setBusinessMode,
        setTenantPlan,
        setTenantPrivacyMode,
        toggleOwnerApproval,
        applySetupPreset,
        toggleSaasFeature,
        activeBranchId,
        setActiveBranchId,
        staffList,
        activeUser,
        setActiveUserId,
        toggleStaffPermission,
        updateStaffFloorAssignment,
        updateStaffBranches,
        addCustomStaffMember,
        activeModule,
        setActiveModule,
        students,
        toggleOnlyStay,
        toggleStudentMeal,
        setStudentLunchLocation,
        toggleStudentLeave,
        leaveAlerts,
        routeDeliveries,
        confirmRouteDelivery,
        adjustEmptyContainerReturn,
        ownerApprovals,
        processOwnerApproval,
        auditLogs,
        overrideReason,
        setOverrideReason,
      }}
    >
      {children}
    </AppSessionContext.Provider>
  );
}

export function useAppSession(): AppSessionContextValue {
  const ctx = useContext(AppSessionContext);
  if (!ctx) {
    throw new Error('useAppSession must be used inside AppSessionProvider');
  }
  return ctx;
}
