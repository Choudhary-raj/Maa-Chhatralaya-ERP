import type { ApiClient } from './apiClient';
import type {
  ApiEnvelope,
  BranchAttendanceSummaryDto,
  BranchDto,
  BulkMarkRequest,
  BulkMarkResultDto,
  PendingAttendanceDto,
} from './types';

/** Both endpoints wrap their payload in { success, message, data }. */
export function createAttendanceApi(client: ApiClient) {
  return {
    /** The tenant's branches. The tenant is taken from the token by the backend. */
    listBranches: async (signal?: AbortSignal): Promise<BranchDto[]> =>
      (await client.get<ApiEnvelope<BranchDto[]>>('/Branch', signal)).data,
    getPending: async (branchId: number, signal?: AbortSignal): Promise<PendingAttendanceDto> =>
      (await client.get<ApiEnvelope<PendingAttendanceDto>>(`/Attendance/pending/branch/${branchId}`, signal)).data,
    getBranchSummary: async (branchId: number, signal?: AbortSignal): Promise<BranchAttendanceSummaryDto> =>
      (await client.get<ApiEnvelope<BranchAttendanceSummaryDto>>(`/Attendance/analytics/summary?branchId=${branchId}`, signal)).data,
    markBulk: async (request: BulkMarkRequest): Promise<BulkMarkResultDto> =>
      (await client.post<ApiEnvelope<BulkMarkResultDto>>('/Attendance/mark/bulk', request)).data,
  };
}

export type AttendanceApi = ReturnType<typeof createAttendanceApi>;
