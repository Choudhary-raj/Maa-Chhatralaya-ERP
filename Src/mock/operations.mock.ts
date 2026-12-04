import type {
  AuditLogEntry,
  DisciplineRepairLog,
  OwnerApprovalItem,
  ParentLeaveAlert,
  ReminderHistoryItem,
  RouteDeliveryState,
  StudentMealRecord,
} from '../types/operations';

export const MOCK_STUDENTS: StudentMealRecord[] = [
  {
    id: 'stu-101',
    name: 'Rohan Deshmukh',
    memberType: 'HOSTEL_RESIDENT',
    floorLabel: 'Floor 1',
    routeId: 'route-school',
    meals: { onlyStay: false, breakfast: true, lunch: true, snacks: true, dinner: true },
    lunchLocation: 'SCHOOL_BULK',
    leave: {
      onLeave: false,
      outTime: '08:25 AM',
      leaveDate: '2026-12-02',
      expectedReturnDate: '2026-12-04',
      notes: 'Family function (parent verified)',
    },
    medical: {
      bloodGroup: 'B+',
      allergiesOrMeds: 'Dust allergy (Cetirizine PRN)',
      emergencyContact: '9823456789 (Father)',
    },
  },
  {
    id: 'stu-102',
    name: 'Ananya Kulkarni',
    memberType: 'HOSTEL_RESIDENT',
    floorLabel: 'Floor 2',
    meals: { onlyStay: true, breakfast: false, lunch: false, snacks: false, dinner: false },
    lunchLocation: 'HOSTEL_DINING',
    leave: {
      onLeave: false,
      outTime: '10:00 AM',
      leaveDate: '2026-12-02',
      expectedReturnDate: '2026-12-03',
      notes: 'Local guardian visit',
    },
    medical: {
      bloodGroup: 'O+',
      allergiesOrMeds: 'No known allergies',
      emergencyContact: '9823112233 (Mother)',
    },
  },
  {
    id: 'stu-103',
    name: 'Kabir Sharma',
    memberType: 'HOSTEL_RESIDENT',
    floorLabel: 'Floor 1',
    meals: { onlyStay: false, breakfast: true, lunch: true, snacks: false, dinner: true },
    lunchLocation: 'HOSTEL_DINING',
    leave: {
      onLeave: false,
      outTime: '09:15 AM',
      leaveDate: '2026-12-02',
      expectedReturnDate: '2026-12-05',
      notes: 'Home weekend leave',
    },
    medical: {
      bloodGroup: 'A+',
      allergiesOrMeds: 'Peanut sensitivity',
      emergencyContact: '9823998877 (Guardian)',
    },
  },
  {
    id: 'stu-104',
    name: 'Sneha Joshi',
    memberType: 'HOSTEL_RESIDENT',
    floorLabel: 'Floor 2',
    routeId: 'route-school',
    meals: { onlyStay: false, breakfast: true, lunch: true, snacks: true, dinner: true },
    lunchLocation: 'SCHOOL_BULK',
    leave: {
      onLeave: true,
      outTime: '07:45 AM',
      leaveDate: '2026-12-02',
      expectedReturnDate: '2026-12-04',
      notes: 'Approved home leave — father picked up',
    },
    medical: {
      bloodGroup: 'AB+',
      allergiesOrMeds: 'None',
      emergencyContact: '9823776655 (Father)',
    },
  },
  {
    id: 'stu-105',
    name: 'Pratik Verma',
    memberType: 'EXTERNAL_MESS',
    floorLabel: 'External Tiffin',
    routeId: 'route-east',
    meals: { onlyStay: false, breakfast: false, lunch: true, snacks: false, dinner: true },
    lunchLocation: 'INDIVIDUAL_TIFFIN',
    leave: {
      onLeave: false,
      outTime: '01:00 PM',
      leaveDate: '2026-12-02',
      expectedReturnDate: '2026-12-03',
      notes: 'Out of station',
    },
  },
  {
    id: 'stu-106',
    name: 'Meera Patil',
    memberType: 'EXTERNAL_MESS',
    floorLabel: 'External Tiffin',
    routeId: 'route-west',
    meals: { onlyStay: false, breakfast: false, lunch: true, snacks: false, dinner: false },
    lunchLocation: 'INDIVIDUAL_TIFFIN',
    leave: {
      onLeave: false,
      outTime: '12:30 PM',
      leaveDate: '2026-12-02',
      expectedReturnDate: '2026-12-03',
      notes: 'Skipped tiffin for today',
    },
  },
];

export const MOCK_INITIAL_LEAVE_ALERTS: ParentLeaveAlert[] = [
  {
    id: 'alert-1',
    studentId: 'stu-104',
    studentName: 'Sneha Joshi',
    outTime: '07:45 AM',
    leaveDate: '2026-12-02',
    expectedReturnDate: '2026-12-04',
    notes: 'Approved home leave — father picked up',
    dispatchedAt: '07:46 AM',
    alertStatus: 'SENT_REALTIME',
  },
];

export const MOCK_ROUTE_DELIVERIES: RouteDeliveryState[] = [
  {
    routeId: 'route-school',
    routeName: 'Route A — Morning School Bulk Containers',
    locationType: 'SCHOOL_BULK',
    delivered: false,
    dispatchedCount: 1,
    emptyReturnedCount: 0,
  },
  {
    routeId: 'route-east',
    routeName: 'Route B — Individual Tiffin East Zone',
    locationType: 'INDIVIDUAL_TIFFIN',
    delivered: true,
    deliveredAt: '12:25 PM',
    dispatchedCount: 1,
    emptyReturnedCount: 0,
  },
  {
    routeId: 'route-west',
    routeName: 'Route C — Annexe Individual Tiffins',
    locationType: 'INDIVIDUAL_TIFFIN',
    delivered: false,
    dispatchedCount: 1,
    emptyReturnedCount: 0,
  },
];

export const MOCK_OWNER_APPROVALS: OwnerApprovalItem[] = [
  {
    id: 'apr-1',
    tenantId: 'tenant-maa',
    title: 'Sibling Discount Request — Floor 1 Admission',
    amount: 5000,
    kind: 'DISCOUNT',
    status: 'PENDING',
  },
  {
    id: 'apr-2',
    tenantId: 'tenant-maa',
    title: 'PDC Bounce Penalty Waiver — Student #104 (Sneha Joshi)',
    amount: 500,
    kind: 'PDC_PENALTY_WAIVER',
    status: 'PENDING',
  },
  {
    id: 'apr-3',
    tenantId: 'tenant-maa',
    title: 'Mid-Session Security Deposit Refund Override — Room 204',
    amount: 2500,
    kind: 'REFUND_SETTLEMENT',
    status: 'PENDING',
  },
];

export const MOCK_DISCIPLINE_REPAIR_LOGS: DisciplineRepairLog[] = [
  {
    id: 'dr-1',
    target: 'Room 104 (Floor 1)',
    kind: 'ROOM_REPAIR',
    note: 'Ceiling fan regulator replacement requested',
    loggedAt: '09:30 AM',
    status: 'OPEN',
  },
  {
    id: 'dr-2',
    target: 'Kabir Sharma (Floor 1)',
    kind: 'DISCIPLINE',
    note: 'Late return past 8:00 PM curfew — verbal warning logged',
    loggedAt: 'Yesterday',
    status: 'RESOLVED',
  },
];

export const MOCK_REMINDER_HISTORY: ReminderHistoryItem[] = [
  {
    id: 'rem-1',
    recipient: 'Parent of Rohan Deshmukh',
    channel: 'WHATSAPP',
    kind: 'FEE_REMINDER',
    message: 'Installment #3 due on 05 Jan 2027 (PDC check reminder)',
    sentAt: '10:15 AM',
  },
  {
    id: 'rem-2',
    recipient: 'Parent of Sneha Joshi',
    channel: 'SMS',
    kind: 'LEAVE_ALERT',
    message: 'Out at 07:45 AM (Return 2026-12-04) — Approved home leave',
    sentAt: '07:46 AM',
  },
];

export const MOCK_AUDIT_LOGS: AuditLogEntry[] = [
  {
    id: 'aud-platform-1',
    timestamp: '08:55 AM',
    scope: 'PLATFORM_SUPER_ADMIN',
    tenantId: 'tenant-maa',
    actorName: 'Aarav Mehta',
    actorRole: 'Super Admin (SaaS)',
    category: 'SUPPORT_ACCESS',
    summary: 'Platform Super Admin session started — Tenant list viewed',
    reason: 'Routine SaaS subscription health check',
  },
  {
    id: 'aud-1',
    timestamp: '09:10 AM',
    scope: 'TENANT',
    tenantId: 'tenant-maa',
    actorName: 'Rajesh Choudhary',
    actorRole: 'Hostel Owner / Admin',
    category: 'SCOPE',
    summary: 'Vikram Patel ko Main Wing A -> Floor 1 & Floor 2 par restrict kiya',
    reason: 'Junior & Senior wing night supervision allocation',
  },
  {
    id: 'aud-2',
    timestamp: '07:46 AM',
    scope: 'TENANT',
    tenantId: 'tenant-maa',
    actorName: 'Suresh Sharma',
    actorRole: 'Warden / Manager',
    category: 'LEAVE',
    summary: 'Sneha Joshi ko Leave par mark kiya (4 meals auto-deducted)',
    reason: 'Approved home leave — father picked up',
  },
];
