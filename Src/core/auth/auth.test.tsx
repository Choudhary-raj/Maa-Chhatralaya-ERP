import { cleanup, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { PermissionGate } from '../components/PermissionGate';
import { AppSessionProvider } from '../context/AppSessionContext';
import { LoginPage } from '../../modules/auth/LoginPage';
import { AuthProvider, SESSION_EXPIRED_NOTICE, useAuth } from './AuthContext';

type Handler = (url: string, init: RequestInit) => Response | Promise<Response>;
const json = (status: number, body?: unknown) =>
  new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });

const LOGIN = { token: 'a.b.c', refreshToken: 'r1', username: 'warden-a', userId: 7, tenantId: 1, roleId: 3 };
let calls: { url: string; init: RequestInit }[] = [];

function mockApi(handler: Handler) {
  calls = [];
  vi.stubGlobal(
    'fetch',
    vi.fn(async (url: RequestInfo | URL, init?: RequestInit) => {
      calls.push({ url: String(url), init: init ?? {} });
      return handler(String(url), init ?? {});
    })
  );
}

function Probe() {
  const auth = useAuth();
  return auth.status === 'authenticated' ? (
    <div>
      <span data-testid="who">{auth.user?.username}</span>
      <button onClick={() => void auth.logout()}>logout</button>
      <button onClick={() => void auth.api.get('/boom').catch(() => undefined)}>call</button>
      <PermissionGate code="attendance.mark" fallback={<span>no-mark</span>}>
        <span>can-mark</span>
      </PermissionGate>
      <PermissionGate code="finance.reporting.read" fallback={<span>no-finance</span>}>
        <span>can-finance</span>
      </PermissionGate>
      <PermissionGate fallback={<span>no-requirement</span>}>
        <span>leak</span>
      </PermissionGate>
    </div>
  ) : (
    <LoginPage />
  );
}

const renderApp = () =>
  render(
    <AuthProvider>
      <AppSessionProvider>
        <Probe />
      </AppSessionProvider>
    </AuthProvider>
  );

async function signIn() {
  const user = userEvent.setup();
  await user.type(screen.getByLabelText('Username'), 'warden-a');
  await user.type(screen.getByLabelText('Password'), 'pw-for-test');
  await user.click(screen.getByRole('button', { name: 'Sign in' }));
  return user;
}

const happy: Handler = (url) => {
  if (url.endsWith('/Auth/login')) return json(200, LOGIN);
  if (url.endsWith('/rbac/me/permissions')) return json(200, [{ code: 'attendance.mark', globalGrant: true, tenantGrant: false }]);
  if (url.endsWith('/Auth/logout')) return new Response(null, { status: 204 });
  return json(200, {});
};

/** Recording in-memory Storage: lets the tests prove nothing is ever written to browser storage. */
function memoryStorage() {
  const data = new Map<string, string>();
  const writes: string[] = [];
  return {
    data,
    writes,
    get length() {
      return data.size;
    },
    getItem: (k: string) => data.get(k) ?? null,
    setItem: (k: string, v: string) => {
      writes.push(k);
      data.set(k, String(v));
    },
    removeItem: (k: string) => void data.delete(k),
    clear: () => data.clear(),
    key: (i: number) => [...data.keys()][i] ?? null,
  };
}
let local = memoryStorage();
let session = memoryStorage();

beforeEach(() => {
  local = memoryStorage();
  session = memoryStorage();
  vi.stubGlobal('localStorage', local);
  vi.stubGlobal('sessionStorage', session);
});
afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('login and permissions', () => {
  it('signs in, loads effective permissions from the backend and gates by them', async () => {
    mockApi(happy);
    renderApp();
    await signIn();
    expect((await screen.findByTestId('who')).textContent).toContain('warden-a');
    expect(screen.getByText('can-mark')).toBeTruthy();
    expect(screen.getByText('no-finance')).toBeTruthy();
    expect(screen.queryByText('leak')).toBeNull(); // gate with no requirement fails closed
    const login = calls.find((c) => c.url.endsWith('/Auth/login'))!;
    expect(JSON.parse(String(login.init.body))).toEqual({ username: 'warden-a', password: 'pw-for-test' });
    const perm = calls.find((c) => c.url.endsWith('/rbac/me/permissions'))!;
    expect((perm.init.headers as Record<string, string>).Authorization).toBe('Bearer a.b.c');
  });

  it('never persists tokens or credentials in browser storage', async () => {
    mockApi(happy);
    renderApp();
    await signIn();
    await screen.findByTestId('who');
    expect(local.writes).toEqual([]);
    expect(session.writes).toEqual([]);
    expect(document.cookie).toBe('');
  });

  it('shows a clear message for wrong credentials and clears the password', async () => {
    mockApi((url) => (url.endsWith('/Auth/login') ? json(401) : json(200, {})));
    renderApp();
    await signIn();
    expect((await screen.findByRole('alert')).textContent).toContain('Incorrect username or password.');
    expect((screen.getByLabelText('Password') as HTMLInputElement).value).toBe('');
    expect(screen.queryByTestId('who')).toBeNull();
  });

  it('shows rate limiting', async () => {
    mockApi((url) => (url.endsWith('/Auth/login') ? json(429, { message: 'Too many requests.' }) : json(200, {})));
    renderApp();
    await signIn();
    expect((await screen.findByRole('alert')).textContent).toContain('Too many sign-in attempts.');
  });

  it('fails closed and revokes the session if permissions cannot be loaded', async () => {
    mockApi((url) => {
      if (url.endsWith('/Auth/login')) return json(200, LOGIN);
      if (url.endsWith('/rbac/me/permissions')) return json(500, { message: 'boom' });
      return new Response(null, { status: 204 });
    });
    renderApp();
    await signIn();
    expect(await screen.findByRole('alert')).toBeTruthy();
    expect(screen.queryByTestId('who')).toBeNull();
    await waitFor(() => expect(calls.some((c) => c.url.endsWith('/Auth/logout'))).toBe(true));
  });

  it('prevents double submission while signing in', async () => {
    let release!: () => void;
    const gate = new Promise<void>((r) => (release = r));
    mockApi(async (url) => {
      if (url.endsWith('/Auth/login')) {
        await gate;
        return json(200, LOGIN);
      }
      return happy(url, {});
    });
    renderApp();
    const user = userEvent.setup();
    await user.type(screen.getByLabelText('Username'), 'warden-a');
    await user.type(screen.getByLabelText('Password'), 'pw');
    const button = screen.getByRole('button', { name: 'Sign in' });
    await user.click(button);
    expect((screen.getByRole('button', { name: /Signing in/ }) as HTMLButtonElement).disabled).toBe(true);
    await user.keyboard('{Enter}');
    release();
    await screen.findByTestId('who');
    expect(calls.filter((c) => c.url.endsWith('/Auth/login'))).toHaveLength(1);
  });
});

describe('logout and expiry', () => {
  it('logout revokes the refresh token server-side and clears the session', async () => {
    mockApi(happy);
    renderApp();
    await signIn();
    const user = userEvent.setup();
    await user.click(await screen.findByText('logout'));
    await screen.findByRole('form', { name: 'Sign in' });
    const out = calls.find((c) => c.url.endsWith('/Auth/logout'))!;
    expect(JSON.parse(String(out.init.body))).toEqual({ refreshToken: 'r1' });
    expect(screen.queryByText('can-mark')).toBeNull();
  });

  it('logout still signs out locally if the server call fails', async () => {
    mockApi((url) => (url.endsWith('/Auth/logout') ? json(500) : happy(url, {})));
    renderApp();
    await signIn();
    await userEvent.setup().click(await screen.findByText('logout'));
    await screen.findByRole('form', { name: 'Sign in' });
  });

  it('returns to login with a notice when the session expires (401 and refresh rejected)', async () => {
    mockApi((url) => {
      if (url.endsWith('/Auth/refresh')) return json(401);
      if (url.endsWith('/boom')) return json(401);
      return happy(url, {});
    });
    renderApp();
    await signIn();
    await userEvent.setup().click(await screen.findByText('call'));
    expect((await screen.findByRole('status')).textContent).toContain(SESSION_EXPIRED_NOTICE);
    expect(screen.queryByTestId('who')).toBeNull();
  });

  it('keeps the user signed in on 403 (backend authority, not a session problem)', async () => {
    mockApi((url) => (url.endsWith('/boom') ? json(403, { message: 'No.' }) : happy(url, {})));
    renderApp();
    await signIn();
    await userEvent.setup().click(await screen.findByText('call'));
    await waitFor(() => expect(calls.some((c) => c.url.endsWith('/boom'))).toBe(true));
    expect(screen.getByTestId('who')).toBeTruthy();
    expect(calls.some((c) => c.url.endsWith('/Auth/refresh'))).toBe(false);
  });

  it('does not carry permissions from one user to the next', async () => {
    let perms = [{ code: 'attendance.mark', globalGrant: true, tenantGrant: false }];
    mockApi((url) => (url.endsWith('/rbac/me/permissions') ? json(200, perms) : happy(url, {})));
    renderApp();
    await signIn();
    await screen.findByText('can-mark');
    await userEvent.setup().click(screen.getByText('logout'));
    await screen.findByRole('form', { name: 'Sign in' });
    perms = [];
    await signIn();
    expect(await screen.findByText('no-mark')).toBeTruthy();
  });
});
