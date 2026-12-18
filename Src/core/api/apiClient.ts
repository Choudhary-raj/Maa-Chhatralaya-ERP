import { ApiError, toApiError } from './ApiError';
import type { TokenStore } from './tokenStore';
import type { ApiErrorBody, RefreshResponse } from './types';

export interface ApiClientOptions {
  /** e.g. "/api". The frontend never sends a tenant id: the backend derives it from the token. */
  baseUrl: string;
  tokens: TokenStore;
  /** Called once when the session can no longer be recovered (refresh failed / revoked). */
  onSessionExpired: () => void;
  fetchFn?: typeof fetch;
}

export interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
  body?: unknown;
  /** Skip the Authorization header and the refresh/retry logic (login, refresh, logout). */
  anonymous?: boolean;
  signal?: AbortSignal;
}

export interface ApiClient {
  request<T>(path: string, options?: RequestOptions): Promise<T>;
  get<T>(path: string, signal?: AbortSignal): Promise<T>;
  post<T>(path: string, body?: unknown, signal?: AbortSignal): Promise<T>;
}

const REFRESH_PATH = '/Auth/refresh';

/**
 * The backend's exception middleware serializes ErrorResponse in PascalCase ({"Message","ErrorCode"}) while
 * controllers and ValidationProblemDetails use camelCase. Accept both by lower-casing the first letter of each
 * top-level key (verified against the real API in the browser).
 */
export function normalizeErrorBody(raw: unknown): ApiErrorBody | null {
  if (!raw || typeof raw !== 'object' || Array.isArray(raw)) return null;
  const out: Record<string, unknown> = {};
  for (const [key, value] of Object.entries(raw as Record<string, unknown>)) {
    out[key.charAt(0).toLowerCase() + key.slice(1)] = value;
  }
  return out as ApiErrorBody;
}

export function createApiClient(options: ApiClientOptions): ApiClient {
  const { baseUrl, tokens, onSessionExpired } = options;
  const doFetch: typeof fetch = options.fetchFn ?? ((...args) => fetch(...args));

  // Single-flight: refresh tokens rotate, so concurrent 401s must share ONE refresh call.
  let refreshInFlight: Promise<boolean> | null = null;

  async function send(path: string, opts: RequestOptions): Promise<Response> {
    const headers: Record<string, string> = { Accept: 'application/json' };
    if (opts.body !== undefined) headers['Content-Type'] = 'application/json';
    if (!opts.anonymous && tokens.accessToken) headers.Authorization = `Bearer ${tokens.accessToken}`;
    try {
      return await doFetch(`${baseUrl}${path}`, {
        method: opts.method ?? (opts.body !== undefined ? 'POST' : 'GET'),
        headers,
        body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined,
        signal: opts.signal,
        credentials: 'omit',
        cache: 'no-store',
      });
    } catch (error) {
      if (error instanceof DOMException && error.name === 'AbortError') throw error;
      throw toApiError(0, null);
    }
  }

  async function parseError(response: Response): Promise<ApiError> {
    let body: ApiErrorBody | null = null;
    try {
      body = normalizeErrorBody(await response.json());
    } catch {
      body = null;
    }
    const retry = Number(response.headers.get('Retry-After'));
    return toApiError(response.status, body, Number.isFinite(retry) && retry > 0 ? retry : undefined);
  }

  async function refreshSession(): Promise<boolean> {
    const refreshToken = tokens.refreshToken;
    if (!refreshToken) return false;
    try {
      const response = await send(REFRESH_PATH, { method: 'POST', body: { refreshToken }, anonymous: true });
      if (!response.ok) return false;
      const data = (await response.json()) as RefreshResponse;
      if (!data.accessToken || !data.refreshToken) return false;
      tokens.set({ accessToken: data.accessToken, refreshToken: data.refreshToken });
      return true;
    } catch {
      return false;
    }
  }

  function refreshOnce(): Promise<boolean> {
    refreshInFlight ??= refreshSession().finally(() => {
      refreshInFlight = null;
    });
    return refreshInFlight;
  }

  async function parseSuccess<T>(response: Response): Promise<T> {
    if (response.status === 204) return undefined as T;
    const text = await response.text();
    return (text ? JSON.parse(text) : undefined) as T;
  }

  async function request<T>(path: string, opts: RequestOptions = {}): Promise<T> {
    const sentWithToken = tokens.accessToken;
    let response = await send(path, opts);

    if (response.status === 401 && !opts.anonymous) {
      // Another request may already have rotated the token while this one was in flight.
      const alreadyRotated = tokens.accessToken !== null && tokens.accessToken !== sentWithToken;
      const recovered = alreadyRotated || (await refreshOnce());
      if (!recovered) {
        tokens.clear();
        onSessionExpired();
        throw toApiError(401, null);
      }
      response = await send(path, opts); // retry exactly once
      if (response.status === 401) {
        tokens.clear();
        onSessionExpired();
        throw toApiError(401, null);
      }
    }

    if (!response.ok) throw await parseError(response);
    return parseSuccess<T>(response);
  }

  return {
    request,
    get: <T>(path: string, signal?: AbortSignal) => request<T>(path, { method: 'GET', signal }),
    post: <T>(path: string, body?: unknown, signal?: AbortSignal) =>
      request<T>(path, { method: 'POST', body: body ?? {}, signal }),
  };
}
