import type { BusinessMode } from './businessMode';

export type SubscriptionPlan = 'Basic' | 'Pro' | 'Enterprise';

/** Super Admin data privacy enforcement levels on tenant data. */
export type PrivacyMode = 'FULL' | 'MASKED' | 'APPROVAL';

export type SetupPreset = 'HOSTEL' | 'PG' | 'COLLEGE';

export interface SaasFeatureToggles {
  setupPreset: SetupPreset;
  strictGatePass: boolean;
  immediateLeaveAlert: boolean;
  lunchContainerDelivery: boolean;
}

export interface FloorInfo {
  id: string;
  name: string;
  roomCount: number;
  capacity: number;
}

export interface BuildingInfo {
  id: string;
  name: string;
  floors: FloorInfo[];
}

export interface BranchInfo {
  id: string;
  name: string;
  city: string;
  buildings: BuildingInfo[];
  routes: { id: string; name: string }[];
}

export interface TenantInfo {
  id: string;
  name: string;
  plan: SubscriptionPlan;
  validityEnd: string;
  status: 'ACTIVE' | 'EXPIRING_SOON' | 'SUSPENDED';
  businessMode: BusinessMode;
  privacyMode: PrivacyMode;
  ownerApprovalGranted: boolean;
  saasFeatures: SaasFeatureToggles;
  branches: BranchInfo[];
}
