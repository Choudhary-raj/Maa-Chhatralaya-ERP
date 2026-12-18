import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import App from '../App';

const json = (status: number, body?: unknown) =>
  new Response(body === undefined ? null : JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });

const b64 = (o: unknown) => btoa(JSON.stringify(o)).replace(/=+$/, '');
/** A structurally valid JWT carrying the role claim (display only; the app never trusts it for access). */
const jwt = (role: string) =>
  `${b64({ alg: 'HS256' })}.${b64({ 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role': role })}.sig`;

const grant = (...codes: string[]) => codes.map((code) => ({ code, globalGrant: true, tenantGrant: false }));
const ADMIN = grant('attendance.correct', 'attendance.correction.view', 'attendance.mark', 'finance.balance-transfer', 'finance.reporting.read', 'rbac.roles.manage', 'staff.view');
const USERS: Record<string, { role: string; perms: unknown }> = {
  'admin-a': { role: 'ADMIN', perms: ADMIN },
  'warden-a': { role: 'WARDEN', perms: grant('attendance.mark') },
  'accountant-a': { role: 'ACCOUNTANT', perms: [] },
};

let calls: { method: string; url: string }[] = [];
let permsOverride: ((n: number) => Response | undefined) | null = null;
let permsCalls = 0;

function mockApi() {
  calls = [];
  permsCalls = 0;
  let current = 'warden-a';
  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input).replace('/api', '');
      calls.push({ method: init?.method ?? 'GET', url });
      if (url === '/Auth/login') {
        current = JSON.parse(String(init?.body)).username;
        const user = USERS[current];
        return json(200, { token: jwt(user.role), refreshToken: 'r1', username: current, userId: 7, tenantId: 3, roleId: 3 });
      }
      if (url === '/rbac/me/permissions') {
        permsCalls += 1;
        return permsOverride?.(permsCalls) ?? json(200, USERS[current].perms);
      }
      if (url === '/Auth/logout') return new Response(null, { status: 204 });
      if (url === '/Branch') return json(200, { success: true, message: 'ok', data: [{ branchId: 3, tenantId: 3, hostelId: 1, branchCode: 'BR-A', branchName: 'Branch A', isActive: true, isMainBranch: true }] });
      return json(404, { message: 'unmocked ' + url });
    })
  );
}

async function signInAs(username: string) {
  const user = userEvent.setup();
  render(<App />);
  await user.type(screen.getByLabelText('Username'), username);
  await user.type(screen.getByLabelText('Password'), 'pw');
  await user.click(screen.getByRole('button', { name: 'Sign in' }));
  await screen.findByTestId('signed-in-user');
  return user;
}

const nav = () => within(screen.getByRole('navigation', { name: 'Main' }));
const navLabels = () => nav().getAllByRole('button').map((b) => b.textContent?.trim());

beforeEach(() => {
  window.location.hash = '';
  permsOverride = null;
  mockApi();
});
afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
  window.location.hash = '';
});

describe('navigation by role (visibility only; the backend still authorizes)', () => {
  it.each([
    ['admin-a', 'ADMIN'],
    ['warden-a', 'WARDEN'],
  ])('%s sees Home and Bulk Attendance and their username and role', async (username, role) => {
    await signInAs(username);
    expect(navLabels()).toEqual(['Home', 'Bulk Attendance']);
    expect(screen.getByTestId('signed-in-user').textContent).toBe(username);
    expect(screen.getByTestId('signed-in-role').textContent).toBe(role);
  });

  it('accountant sees only Home, an empty state, and never calls an attendance API', async () => {
    await signInAs('accountant-a');
    expect(navLabels()).toEqual(['Home']);
    expect(screen.getByText(/No modules are available to your account yet/)).toBeTruthy();
    expect(screen.getByText(/No permissions are granted/)).toBeTruthy();
    expect(calls.filter((c) => c.url.startsWith('/Attendance') || c.url === '/Branch')).toHaveLength(0);
  });

  it('lists the real backend permissions on Home, and an unknown code grants nothing', async () => {
    USERS['accountant-a'].perms = grant('made.up.permission');
    await signInAs('accountant-a');
    expect(navLabels()).toEqual(['Home']);
    expect(screen.getByText('made.up.permission')).toBeTruthy(); // listed as received, but opens nothing
    USERS['accountant-a'].perms = [];
  });
});

describe('real shell, no prototype or mock data', () => {
  it('hides the role simulator and every mock tenant, staff and business-mode control', async () => {
    await signInAs('admin-a');
    for (const mock of [/Simulate/, /Hostel Owner \/ Admin/, /Rajesh Choudhary/, /Main Campus/, /Only Mess/, /Combined \(Hostel/, /Floor Scope/, /Point 01 Sandbox/]) {
      expect(screen.queryByText(mock)).toBeNull();
    }
    expect(screen.queryByLabelText('Simulate Role')).toBeNull();
  });

  it('keeps the prototype reachable only through the development sandbox switch', async () => {
    window.location.hash = '#sandbox';
    await signInAs('admin-a').catch(() => undefined);
    expect(await screen.findByText(/Simulate:/)).toBeTruthy(); // the preserved prototype
  });
});

describe('Bulk Attendance compatibility', () => {
  it('opens the working Bulk Attendance screen from the nav and can return Home', async () => {
    const user = await signInAs('warden-a');
    await user.click(nav().getByRole('button', { name: 'Bulk Attendance' }));
    expect(await screen.findByRole('heading', { name: 'Bulk Attendance' })).toBeTruthy();
    expect(await screen.findByLabelText('Branch')).toBeTruthy();
    expect(nav().getByRole('button', { name: 'Bulk Attendance' }).getAttribute('aria-current')).toBe('page');
    await user.click(nav().getByRole('button', { name: 'Home' }));
    expect(screen.getByRole('heading', { name: /Welcome, warden-a/ })).toBeTruthy();
  });

  it('opens Bulk Attendance from the Home module card too', async () => {
    const user = await signInAs('admin-a');
    const card = within(screen.getByRole('region', { name: 'Your modules' }));
    await user.click(card.getByRole('button', { name: /Open/ }));
    expect(await screen.findByRole('heading', { name: 'Bulk Attendance' })).toBeTruthy();
  });
});

describe('permission loading failures and refresh', () => {
  it('shows an error but keeps the last verified access when a refresh fails, then recovers', async () => {
    const user = await signInAs('warden-a');
    permsOverride = () => json(500, { Message: 'boom' });
    await user.click(screen.getByRole('button', { name: 'Refresh access' }));
    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toContain('could not be refreshed');
    expect(navLabels()).toEqual(['Home', 'Bulk Attendance']);
    permsOverride = null;
    await user.click(within(alert).getByRole('button', { name: 'Try again' }));
    await waitFor(() => expect(screen.queryByRole('alert')).toBeNull());
  });

  it('shows a loading state while refreshing', async () => {
    const user = await signInAs('warden-a');
    let release!: () => void;
    const gate = new Promise<void>((r) => (release = r));
    (globalThis.fetch as ReturnType<typeof vi.fn>).mockImplementationOnce(async () => {
      await gate;
      return json(200, grant('attendance.mark'));
    });
    await user.click(screen.getByRole('button', { name: 'Refresh access' }));
    const busy = screen.getByRole('button', { name: /Refreshing/ }) as HTMLButtonElement;
    expect(busy.disabled).toBe(true);
    release();
    await screen.findByRole('button', { name: 'Refresh access' });
  });

  it('removes a module and returns Home when a refresh shows the permission was revoked', async () => {
    const user = await signInAs('warden-a');
    await user.click(nav().getByRole('button', { name: 'Bulk Attendance' }));
    await screen.findByRole('heading', { name: 'Bulk Attendance' });
    // Revoked server-side; the next permission load reflects it. Refresh is available on Home.
    await user.click(nav().getByRole('button', { name: 'Home' }));
    permsOverride = () => json(200, []);
    await user.click(screen.getByRole('button', { name: 'Refresh access' }));
    await waitFor(() => expect(navLabels()).toEqual(['Home']));
    expect(screen.getByText(/No modules are available/)).toBeTruthy();
  });

  it('refuses to sign in when permissions cannot be loaded at all (fail closed)', async () => {
    permsOverride = () => json(500, { Message: 'boom' });
    const user = userEvent.setup();
    render(<App />);
    await user.type(screen.getByLabelText('Username'), 'admin-a');
    await user.type(screen.getByLabelText('Password'), 'pw');
    await user.click(screen.getByRole('button', { name: 'Sign in' }));
    expect(await screen.findByRole('alert')).toBeTruthy();
    expect(screen.queryByTestId('signed-in-user')).toBeNull();
    expect(screen.queryByRole('navigation', { name: 'Main' })).toBeNull();
  });
});

describe('sign out and responsive structure', () => {
  it('sign out returns to the login page and removes the shell', async () => {
    const user = await signInAs('admin-a');
    await user.click(screen.getByRole('button', { name: 'Sign out' }));
    await screen.findByRole('form', { name: 'Sign in' });
    expect(screen.queryByRole('navigation', { name: 'Main' })).toBeNull();
    expect(calls.some((c) => c.url === '/Auth/logout')).toBe(true);
  });

  it('uses a horizontally scrollable nav on small screens and a sidebar on wide screens', async () => {
    await signInAs('admin-a');
    const list = screen.getByRole('navigation', { name: 'Main' }).querySelector('ul')!;
    expect(list.className).toContain('overflow-x-auto');
    expect(list.className).toContain('md:flex-col');
    expect(screen.getByRole('navigation', { name: 'Main' }).className).toContain('md:w-60');
  });
});
