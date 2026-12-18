import {
  createContext,
  useCallback,
  useContext,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import {
  API_BASE_URL,
  ApiError,
  TokenStore,
  createApiClient,
  createAuthApi,
  type ApiClient,
} from '../api';
import { readRoleCode } from './jwt';

export interface AuthUser {
  userId: number;
  tenantId: number;
  roleId: number;
  username: string;
  /** Display only; never used to decide access. */
  roleCode: string | null;
}

export type AuthStatus = 'anonymous' | 'signing-in' | 'authenticated';
export type PermissionsState = 'ready' | 'refreshing' | 'error';

interface AuthContextValue {
  status: AuthStatus;
  user: AuthUser | null;
  /** Backend-granted permission codes for the signed-in user. */
  permissions: ReadonlySet<string>;
  /** State of the latest permission (re)load. 'error' keeps the last verified permissions and asks the user to retry. */
  permissionsState: PermissionsState;
  /** Why the user is signed out (e.g. session expired), if it was not their choice. */
  notice: string | null;
  error: string | null;
  login: (username: string, password: string) => Promise<boolean>;
  logout: () => Promise<void>;
  refreshPermissions: () => Promise<void>;
  hasPermission: (code: string) => boolean;
  /** Authenticated, typed API client. Tenant is derived server-side from the token. */
  api: ApiClient;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export const SESSION_EXPIRED_NOTICE = 'Your session has expired. Please sign in again.';
const EMPTY: ReadonlySet<string> = new Set();

function loginErrorMessage(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.status === 401) return 'Incorrect username or password.';
    if (error.status === 429) {
      const wait = error.retryAfterSeconds ? ` Try again in ${error.retryAfterSeconds} seconds.` : '';
      return `Too many sign-in attempts.${wait}`;
    }
    return error.message;
  }
  return 'Sign-in failed. Please try again.';
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>('anonymous');
  const [user, setUser] = useState<AuthUser | null>(null);
  const [permissions, setPermissions] = useState<ReadonlySet<string>>(EMPTY);
  const [permissionsState, setPermissionsState] = useState<PermissionsState>('ready');
  const [notice, setNotice] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const tokensRef = useRef(new TokenStore());
  // Guards against a stale async result (e.g. permissions) landing after sign-out or a new sign-in.
  const generationRef = useRef(0);

  const resetLocalSession = useCallback(() => {
    generationRef.current += 1;
    tokensRef.current.clear();
    setUser(null);
    setPermissions(EMPTY);
    setPermissionsState('ready');
    setStatus('anonymous');
  }, []);

  const api = useMemo(
    () =>
      createApiClient({
        baseUrl: API_BASE_URL,
        tokens: tokensRef.current,
        onSessionExpired: () => {
          resetLocalSession();
          setNotice(SESSION_EXPIRED_NOTICE);
        },
      }),
    [resetLocalSession]
  );
  const authApi = useMemo(() => createAuthApi(api), [api]);

  const loadPermissions = useCallback(
    async (generation: number): Promise<ReadonlySet<string>> => {
      const list = await authApi.getMyPermissions();
      if (generation !== generationRef.current) return EMPTY;
      return new Set(list.filter((p) => p.globalGrant || p.tenantGrant).map((p) => p.code));
    },
    [authApi]
  );

  const login = useCallback(
    async (username: string, password: string): Promise<boolean> => {
      setError(null);
      setNotice(null);
      setStatus('signing-in');
      const generation = ++generationRef.current;
      try {
        const result = await authApi.login({ username: username.trim(), password });
        tokensRef.current.set({ accessToken: result.token, refreshToken: result.refreshToken });
        const granted = await loadPermissions(generation);
        if (generation !== generationRef.current) return false;
        setUser({
          userId: result.userId,
          tenantId: result.tenantId,
          roleId: result.roleId,
          username: result.username,
          roleCode: readRoleCode(result.token),
        });
        setPermissions(granted);
        setPermissionsState('ready');
        setStatus('authenticated');
        return true;
      } catch (e) {
        // Fail closed: a session whose permissions cannot be loaded is not used. Revoke it server-side.
        const refreshToken = tokensRef.current.refreshToken;
        if (refreshToken) void authApi.logout(refreshToken).catch(() => undefined);
        if (generation === generationRef.current) {
          resetLocalSession();
          setError(loginErrorMessage(e));
        }
        return false;
      }
    },
    [authApi, loadPermissions, resetLocalSession]
  );

  const logout = useCallback(async () => {
    const refreshToken = tokensRef.current.refreshToken;
    resetLocalSession(); // sign out locally first; never leave the UI signed in if the call fails
    setNotice(null);
    setError(null);
    if (refreshToken) {
      try {
        await authApi.logout(refreshToken);
      } catch {
        /* best effort: the token also expires server-side */
      }
    }
  }, [authApi, resetLocalSession]);

  const refreshPermissions = useCallback(async () => {
    const generation = generationRef.current;
    setPermissionsState('refreshing');
    try {
      const granted = await loadPermissions(generation);
      if (generation !== generationRef.current) return;
      setPermissions(granted);
      setPermissionsState('ready');
    } catch {
      // A 401 already signed the user out via the client. Otherwise keep the last verified permissions
      // (the backend still authorizes every request) and tell the user the refresh failed.
      if (generation === generationRef.current) setPermissionsState('error');
    }
  }, [loadPermissions]);

  const hasPermission = useCallback((code: string) => permissions.has(code), [permissions]);

  const value = useMemo<AuthContextValue>(
    () => ({ status, user, permissions, permissionsState, notice, error, login, logout, refreshPermissions, hasPermission, api }),
    [status, user, permissions, permissionsState, notice, error, login, logout, refreshPermissions, hasPermission, api]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
