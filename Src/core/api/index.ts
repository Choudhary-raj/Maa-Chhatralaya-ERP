export { ApiError } from './ApiError';
export { createApiClient } from './apiClient';
export type { ApiClient } from './apiClient';
export { createAuthApi } from './authApi';
export type { AuthApi } from './authApi';
export { createAttendanceApi } from './attendanceApi';
export type { AttendanceApi } from './attendanceApi';
export { createStudentApi, buildStudentListQuery } from './studentApi';
export type { StudentApi, StudentListQuery } from './studentApi';
export { TokenStore } from './tokenStore';
export * from './types';

/** Same-origin by default: the Vite dev server proxies /api to the .NET API (the API has no CORS policy). */
export const API_BASE_URL: string = import.meta.env.VITE_API_BASE_URL ?? '/api';
