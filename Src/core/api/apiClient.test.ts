import { describe, expect, it, vi } from 'vitest';
import { ApiError } from './ApiError';
import { createApiClient } from './apiClient';
import { TokenStore } from './tokenStore';

const json = (status: number, body?: unknown, headers: Record<string, string> = {}) =>
  new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json', ...headers },
  });

function setup(handler: (url: string, init: RequestInit) => Response | Promise<Response>) {
  const tokens = new TokenStore();
  tokens.set({ accessToken: 'old-access', refreshToken: 'old-refresh' });
  const calls: { url: string; init: RequestInit }[] = [];
  const fetchFn = vi.fn(async (url: RequestInfo | URL, init?: RequestInit) => {
    calls.push({ url: String(url), init: init ?? {} });
    return handler(String(url), init ?? {});
  }) as unknown as typeof fetch;
  const onSessionExpired = vi.fn();
  const client = createApiClient({ baseUrl: '/api', tokens, onSessionExpired, fetchFn });
  return { client, tokens, calls, onSessionExpired };
}

async function failure(promise: Promise<unknown>): Promise<ApiError> {
  try {
    await promise;
  } catch (e) {
    return e as ApiError;
  }
  throw new Error('expected the request to fail');
}

const authHeader = (init: RequestInit) => (init.headers as Record<string, string>).Authorization;

describe('api client', () => {
  it('sends the bearer token and never a tenant header or cookies', async () => {
    const { client, calls } = setup(() => json(200, { ok: true }));
    await client.get('/things');
    expect(authHeader(calls[0].init)).toBe('Bearer old-access');
    expect(Object.keys(calls[0].init.headers as object).map((k) => k.toLowerCase())).not.toContain('x-tenant-id');
    expect(calls[0].init.credentials).toBe('omit');
  });

  it('does not attach a token to anonymous calls', async () => {
    const { client, calls } = setup(() => json(200, {}));
    await client.request('/Auth/login', { method: 'POST', body: {}, anonymous: true });
    expect(authHeader(calls[0].init)).toBeUndefined();
  });

  it('refreshes once on 401, rotates the tokens and retries the request', async () => {
    const { client, tokens, calls } = setup((url, init) => {
      if (url.endsWith('/Auth/refresh')) return json(200, { accessToken: 'new-access', refreshToken: 'new-refresh' });
      return authHeader(init) === 'Bearer new-access' ? json(200, { v: 1 }) : json(401);
    });
    await expect(client.get('/things')).resolves.toEqual({ v: 1 });
    expect(tokens.accessToken).toBe('new-access');
    expect(tokens.refreshToken).toBe('new-refresh');
    expect(calls.map((c) => c.url)).toEqual(['/api/things', '/api/Auth/refresh', '/api/things']);
  });

  it('shares ONE refresh across concurrent 401s (refresh tokens rotate)', async () => {
    let refreshes = 0;
    const { client } = setup(async (url, init) => {
      if (url.endsWith('/Auth/refresh')) {
        refreshes += 1;
        await new Promise((r) => setTimeout(r, 10));
        return json(200, { accessToken: 'new-access', refreshToken: 'new-refresh' });
      }
      return authHeader(init) === 'Bearer new-access' ? json(200, {}) : json(401);
    });
    await Promise.all([client.get('/a'), client.get('/b'), client.get('/c')]);
    expect(refreshes).toBe(1);
  });

  it('expires the session when refresh fails, clearing tokens', async () => {
    const { client, tokens, onSessionExpired } = setup((url) =>
      url.endsWith('/Auth/refresh') ? json(401) : json(401)
    );
    await expect(client.get('/things')).rejects.toMatchObject({ status: 401 });
    expect(onSessionExpired).toHaveBeenCalledTimes(1);
    expect(tokens.accessToken).toBeNull();
    expect(tokens.refreshToken).toBeNull();
  });

  it('expires the session when the retried request is still 401', async () => {
    const { client, onSessionExpired } = setup((url) =>
      url.endsWith('/Auth/refresh') ? json(200, { accessToken: 'n', refreshToken: 'n2' }) : json(401)
    );
    await expect(client.get('/things')).rejects.toBeInstanceOf(ApiError);
    expect(onSessionExpired).toHaveBeenCalledTimes(1);
  });

  it('treats 403 as forbidden: no refresh, no sign-out', async () => {
    const { client, tokens, calls, onSessionExpired } = setup(() =>
      json(403, { message: 'Not allowed here.', errorCode: 'FORBIDDEN' })
    );
    const error = await failure(client.get('/secret'));
    expect(error).toBeInstanceOf(ApiError);
    expect(error.isForbidden).toBe(true);
    expect(error.message).toBe('Not allowed here.');
    expect(calls).toHaveLength(1);
    expect(onSessionExpired).not.toHaveBeenCalled();
    expect(tokens.accessToken).toBe('old-access');
  });

  it('surfaces 409 business-rule messages and codes', async () => {
    const { client } = setup(() => json(409, { message: 'Already marked.', errorCode: 'BUSINESS_RULE', traceId: 't1' }));
    const error = await failure(client.post('/x', {}));
    expect(error.isConflict).toBe(true);
    expect(error.errorCode).toBe('BUSINESS_RULE');
    expect(error.message).toBe('Already marked.');
    expect(error.traceId).toBe('t1');
  });

  it('reads the real PascalCase ErrorResponse produced by the backend exception middleware', async () => {
    const { client } = setup(() =>
      json(409, { Success: false, Message: 'Attendance has already been marked for this student on this date. Already marked: 8.', Details: null, ErrorCode: 'BUSINESS_RULE', TraceId: 'abc' })
    );
    const error = await failure(client.post('/Attendance/mark/bulk', {}));
    expect(error.message).toContain('already been marked');
    expect(error.errorCode).toBe('BUSINESS_RULE');
    expect(error.traceId).toBe('abc');
  });

  it('reads ASP.NET validation problem details for 400', async () => {
    const { client } = setup(() => json(400, { title: 'One or more validation errors occurred.', status: 400, errors: { Entries: ['Too many entries.'] } }));
    const error = await failure(client.post('/Attendance/mark/bulk', {}));
    expect(error.isBadRequest).toBe(true);
    expect(error.message).toBe('Too many entries.');
  });

  it('reports rate limiting with Retry-After', async () => {
    const { client } = setup(() => json(429, { message: 'Too many requests.' }, { 'Retry-After': '30' }));
    const error = await failure(client.request('/Auth/login', { method: 'POST', body: {}, anonymous: true }));
    expect(error.status).toBe(429);
    expect(error.retryAfterSeconds).toBe(30);
  });

  it('maps transport failures to status 0 and handles 204', async () => {
    const down = createApiClient({
      baseUrl: '/api',
      tokens: new TokenStore(),
      onSessionExpired: vi.fn(),
      fetchFn: (async () => {
        throw new TypeError('failed');
      }) as unknown as typeof fetch,
    });
    await expect(down.get('/x')).rejects.toMatchObject({ status: 0 });
    const { client } = setup(() => new Response(null, { status: 204 }));
    await expect(client.post('/x')).resolves.toBeUndefined();
  });
});
