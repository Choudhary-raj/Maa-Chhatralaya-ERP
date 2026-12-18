import type { ApiClient } from './apiClient';
import type { ApiEnvelope, BranchDto, StudentListItemDto, StudentListPageDto } from './types';

export interface StudentListQuery {
  page: number;
  pageSize: number;
  /** Part of the name or student code; blank means no text filter. */
  search?: string;
  /** A FILTER only. It narrows the list; it is not an access restriction. */
  branchId?: number | null;
  isActive?: boolean | null;
}

export function buildStudentListQuery(query: StudentListQuery): string {
  const params = new URLSearchParams();
  params.set('page', String(query.page));
  params.set('pageSize', String(query.pageSize));
  const search = query.search?.trim();
  if (search) params.set('search', search);
  if (query.branchId != null) params.set('branchId', String(query.branchId));
  if (query.isActive != null) params.set('isActive', String(query.isActive));
  return params.toString();
}

/**
 * Copies only the documented fields of a row, so that nothing else the server might one day add (contact data
 * in particular) can reach the screen.
 */
function toRow(raw: StudentListItemDto): StudentListItemDto {
  return {
    studentId: raw.studentId,
    studentCode: raw.studentCode,
    fullName: raw.fullName,
    branchId: raw.branchId,
    branchName: raw.branchName ?? null,
    roomId: raw.roomId,
    roomNumber: raw.roomNumber ?? null,
    bedId: raw.bedId,
    bedNumber: raw.bedNumber ?? null,
    isActive: raw.isActive,
  };
}

/** Student endpoints. Authorization is the backend's: the list needs the student.view permission. */
export function createStudentApi(client: ApiClient) {
  return {
    list: async (query: StudentListQuery, signal?: AbortSignal): Promise<StudentListPageDto> => {
      const data = (await client.get<ApiEnvelope<StudentListPageDto>>(`/Student/list?${buildStudentListQuery(query)}`, signal)).data;
      return {
        items: (data.items ?? []).map(toRow),
        page: data.page,
        pageSize: data.pageSize,
        totalCount: data.totalCount,
        totalPages: data.totalPages,
      };
    },
    /** The tenant's branches, for the filter. The tenant comes from the token. */
    listBranches: async (signal?: AbortSignal): Promise<BranchDto[]> =>
      (await client.get<ApiEnvelope<BranchDto[]>>('/Branch', signal)).data,
  };
}

export type StudentApi = ReturnType<typeof createStudentApi>;
