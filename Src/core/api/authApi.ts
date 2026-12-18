import type { ApiClient } from './apiClient';
import type { EffectivePermission, LoginRequest, LoginResponse } from './types';

export function createAuthApi(client: ApiClient) {
  return {
    login: (credentials: LoginRequest) =>
      client.request<LoginResponse>('/Auth/login', { method: 'POST', body: credentials, anonymous: true }),
    /** Revokes the refresh token server-side. Needs no access token. */
    logout: (refreshToken: string) =>
      client.request<void>('/Auth/logout', { method: 'POST', body: { refreshToken }, anonymous: true }),
    /** The signed-in user's effective permissions, as decided by the backend. */
    getMyPermissions: (signal?: AbortSignal) =>
      client.get<EffectivePermission[]>('/rbac/me/permissions', signal),
  };
}

export type AuthApi = ReturnType<typeof createAuthApi>;
