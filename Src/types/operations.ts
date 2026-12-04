export type LunchLocation = 'HOSTEL_DINING' | 'SCHOOL_BULK' | 'INDIVIDUAL_TIFFIN';

export interface MealSelection {
  onlyStay: boolean;
  breakfast: boolean;
  lunch: boolean;
  snacks: boolean;
  dinner: boolean;
}

export interface LeaveDetails {
  onLeave: boolean;
  outTime: string;
  leaveDate: string;
  expectedReturnDate: string;
  notes: string;
}

export interface StudentMedicalInfo {
  bloodGroup: string;
  allergiesOrMeds: string;
  emergencyContact: string;
}

export interface StudentMealRecord {
  id: string;
  name: string;
  memberType: 'HOSTEL_RESIDENT' | 'EXTERNAL_MESS';
  floorLabel: string;
  routeId?: string;
  meals: MealSelection;
  lunchLocation: LunchLocation;
  leave: LeaveDetails;
  medical?: StudentMedicalInfo;
}

export interface ParentLeaveAlert {
  id: string;
  studentId: string;
  studentName: string;
  outTime: string;
  leaveDate: string;
  expectedReturnDate: string;
  notes: string;
  dispatchedAt: string;
  alertStatus: 'SENT_REALTIME' | 'SKIPPED_SETTING_OFF';
}

export interface RouteDeliveryState {
  routeId: string;
  routeName: string;
  locationType: 'SCHOOL_BULK' | 'INDIVIDUAL_TIFFIN';
  delivered: boolean;
  deliveredAt?: string;
  dispatchedCount: number;
  emptyReturnedCount: number;
}

export interface DisciplineRepairLog {
  id: string;
  target: string;
  kind: 'DISCIPLINE' | 'ROOM_REPAIR';
  note: string;
  loggedAt: string;
  status: 'OPEN' | 'RESOLVED';
}

export interface ReminderHistoryItem {
  id: string;
  recipient: string;
  channel: 'WHATSAPP' | 'SMS' | 'APP_ALERT';
  kind: 'FEE_REMINDER' | 'LEAVE_ALERT' | 'ATTENDANCE_ALERT';
  message: string;
  sentAt: string;
}

export type AuditCategory =
  | 'PERMISSION'
  | 'SCOPE'
  | 'PRIVACY'
  | 'MEAL'
  | 'LEAVE'
  | 'DELIVERY'
  | 'SAAS_TOGGLE'
  | 'PENALTY_RULE'
  | 'SUPPORT_ACCESS'
  | 'STAFF_GOVERNANCE'
  | 'DISCIPLINE_REPAIR'
  | 'EXPORT';

/** Strictly isolates Platform Super Admin logs from Tenant/Owner/Staff logs. */
export type AuditScope = 'PLATFORM_SUPER_ADMIN' | 'TENANT';

export interface AuditLogEntry {
  id: string;
  timestamp: string;
  scope: AuditScope;
  tenantId?: string;
  actorName: string;
  actorRole: string;
  category: AuditCategory;
  summary: string;
  reason?: string;
}

export interface OwnerApprovalItem {
  id: string;
  tenantId: string;
  title: string;
  amount: number;
  kind: 'DISCOUNT' | 'PDC_PENALTY_WAIVER' | 'REFUND_SETTLEMENT';
  status: 'PENDING' | 'APPROVED' | 'WAIVED';
}
