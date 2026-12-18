/** Wire contracts verified against backend/MaaChhatralaya.Application/DTOs (ASP.NET camelCase JSON). */

/** POST /api/Auth/login */
export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  refreshToken: string;
  username: string;
  userId: number;
  tenantId: number;
  roleId: number;
}

/** POST /api/Auth/refresh (rotating refresh token) */
export interface RefreshResponse {
  accessToken: string;
  refreshToken: string;
}

/** GET /api/rbac/me/permissions */
export interface EffectivePermission {
  code: string;
  globalGrant: boolean;
  tenantGrant: boolean;
}

/** Backend ErrorResponse envelope, or ASP.NET ValidationProblemDetails for 400 model-validation failures. */
export interface ApiErrorBody {
  success?: boolean;
  message?: string;
  details?: string | null;
  errorCode?: string | null;
  traceId?: string | null;
  /** ValidationProblemDetails: field -> messages. */
  errors?: Record<string, string[]>;
  title?: string;
  detail?: string;
}

/** ApiResponse<T> envelope used by the attendance and branch controllers. */
export interface ApiEnvelope<T> {
  success: boolean;
  message: string;
  data: T;
}

/** GET /api/Branch (BranchResponse). */
export interface BranchDto {
  branchId: number;
  tenantId: number;
  hostelId: number | null;
  branchCode: string;
  branchName: string;
  isActive: boolean;
  isMainBranch: boolean;
}

/** GET /api/Attendance/pending/branch/{branchId} (PendingAttendanceDto). */
export interface PendingStudentDto {
  studentId: number;
  studentCode: string;
  fullName: string;
  roomId: number | null;
  bedId: number | null;
}

export interface PendingAttendanceDto {
  branchId: number;
  /** Hostel-local calendar date, serialized as "YYYY-MM-DDT00:00:00". */
  date: string;
  timeZone: string;
  eligibleStudents: number;
  markedCount: number;
  pendingCount: number;
  students: PendingStudentDto[];
}

/** GET /api/Attendance/analytics/summary?branchId= (BranchAttendanceSummaryDto): marked records only. */
export interface BranchAttendanceSummaryDto {
  branchId: number;
  presentCount: number;
  absentCount: number;
  totalMarked: number;
  markedAttendancePercentage: number | null;
  markedAttendancePercentageLabel: string;
  /** Hostel-local calendar date, serialized as "YYYY-MM-DDT00:00:00". */
  date: string;
}

/** POST /api/Attendance/mark/bulk */
export interface BulkMarkEntry {
  studentId: number;
  /** Always explicit: the backend requires it and never assumes a status. */
  isPresent: boolean;
}

export interface BulkMarkRequest {
  branchId: number;
  entries: BulkMarkEntry[];
}

export interface BulkMarkResultDto {
  branchId: number;
  date: string;
  markedCount: number;
  presentCount: number;
  absentCount: number;
  attendanceIds: number[];
}

/**
 * GET /api/Student/list (StudentListItemDto). A deliberately slim row: the backend never returns mobile,
 * email or address here, and this type has no field for them.
 */
export interface StudentListItemDto {
  studentId: number;
  studentCode: string;
  fullName: string;
  branchId: number;
  branchName: string | null;
  roomId: number;
  roomNumber: string | null;
  bedId: number;
  bedNumber: string | null;
  isActive: boolean;
}

/** GET /api/Student/list data (StudentListResponse). TotalCount/TotalPages describe the whole filtered result. */
export interface StudentListPageDto {
  items: StudentListItemDto[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}
