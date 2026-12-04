import type { TenantInfo } from '../types/tenant';

export const MOCK_TENANTS: TenantInfo[] = [
  {
    id: 'tenant-maa',
    name: 'Maa Chhatralaya (Primary Reference)',
    plan: 'Enterprise',
    validityEnd: '2027-03-31',
    status: 'ACTIVE',
    businessMode: 'COMBINED',
    privacyMode: 'MASKED',
    ownerApprovalGranted: false,
    saasFeatures: {
      setupPreset: 'HOSTEL',
      strictGatePass: true,
      immediateLeaveAlert: true,
      lunchContainerDelivery: true,
    },
    branches: [
      {
        id: 'branch-main',
        name: 'Maa Chhatralaya — Main Campus',
        city: 'Pune',
        buildings: [
          {
            id: 'bldg-a',
            name: 'Main Wing A',
            floors: [
              { id: 'fl-1', name: 'Floor 1 (Junior Batch)', roomCount: 8, capacity: 36 },
              { id: 'fl-2', name: 'Floor 2 (Senior Batch)', roomCount: 8, capacity: 36 },
              { id: 'fl-3', name: 'Floor 3 (AC / Special)', roomCount: 6, capacity: 36 },
            ],
          },
        ],
        routes: [
          { id: 'route-school', name: 'Route A — Morning School Bulk Containers' },
          { id: 'route-east', name: 'Route B — Individual Tiffin East Zone' },
        ],
      },
      {
        id: 'branch-ext',
        name: 'Maa Chhatralaya — Annexe Branch',
        city: 'Pune',
        buildings: [
          {
            id: 'bldg-b',
            name: 'Annexe Block B',
            floors: [
              { id: 'fl-b1', name: 'Annexe Floor 1', roomCount: 5, capacity: 24 },
              { id: 'fl-b2', name: 'Annexe Floor 2', roomCount: 5, capacity: 24 },
            ],
          },
        ],
        routes: [{ id: 'route-west', name: 'Route C — Annexe Individual Tiffins' }],
      },
    ],
  },
  {
    id: 'tenant-vidya',
    name: 'Vidya Boys Hostel',
    plan: 'Pro',
    validityEnd: '2027-01-15',
    status: 'ACTIVE',
    businessMode: 'ONLY_HOSTEL',
    privacyMode: 'APPROVAL',
    ownerApprovalGranted: false,
    saasFeatures: {
      setupPreset: 'COLLEGE',
      strictGatePass: false,
      immediateLeaveAlert: true,
      lunchContainerDelivery: false,
    },
    branches: [
      {
        id: 'vidya-1',
        name: 'Vidya Main Hostel',
        city: 'Nashik',
        buildings: [
          {
            id: 'vidya-b1',
            name: 'Block 1',
            floors: [
              { id: 'v-fl-1', name: 'Floor 1', roomCount: 10, capacity: 40 },
              { id: 'v-fl-2', name: 'Floor 2', roomCount: 10, capacity: 40 },
            ],
          },
        ],
        routes: [],
      },
    ],
  },
  {
    id: 'tenant-annapurna',
    name: 'Annapurna Tiffin & Mess Center',
    plan: 'Basic',
    validityEnd: '2026-12-20',
    status: 'EXPIRING_SOON',
    businessMode: 'ONLY_MESS',
    privacyMode: 'FULL',
    ownerApprovalGranted: true,
    saasFeatures: {
      setupPreset: 'PG',
      strictGatePass: false,
      immediateLeaveAlert: false,
      lunchContainerDelivery: true,
    },
    branches: [
      {
        id: 'anna-1',
        name: 'Central Kitchen Hub',
        city: 'Jaipur',
        buildings: [],
        routes: [
          { id: 'anna-r1', name: 'College Gate Route' },
          { id: 'anna-r2', name: 'Coaching Hub Route' },
        ],
      },
    ],
  },
];
