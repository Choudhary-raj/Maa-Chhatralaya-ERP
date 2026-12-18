import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuthProvider, useAuth } from '../../core/auth/AuthContext';
import { LoginPage } from '../auth/LoginPage';
import { StudentsPage } from './StudentsPage';

type Json = unknown;
const json = (status: number, body?: Json) =>
  new Response(body === undefined ? null : JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
const envelope = (data: Json) => json(200, { success: true, message: 'ok', data });

const LOGIN = { token: 'a.b.c', refreshToken: 'r1', username: 'accountant-a', userId: 7, tenantId: 1, roleId: 3 };
const VIEW = [{ code: 'student.view', globalGrant: true, tenantGrant: false }];

const BRANCHES = [
  { branchId: 1, tenantId: 1, hostelId: 10, branchCode: 'MAIN', branchName: 'Main Campus', isActive: true, isMainBranch: true },
  { branchId: 2, tenantId: 1, hostelId: 10, branchCode: 'ANX', branchName: 'Annexe', isActive: false, isMainBranch: false },
];

/** The server's row. The extra contact fields are what a careless backend might one day add: they must never show. */
const row = (id: number, over: Record<string, unknown> = {}) => ({
  studentId: id,
  studentCode: `MCH-${String(id).padStart(4, '0')}`,
  fullName: `Student ${id}`,
  branchId: 1,
  branchName: 'Main Campus',
  roomId: 5,
  roomNumber: 'R-101',
  bedId: 9,
  bedNumber: 'B-2',
  isActive: true,
  mobileNumber: '9876543210',
  email: 'private@example.test',
  address: '12 Secret Street',
  ...over,
});

function pageOf(ids: number[], page: number, totalCount: number, pageSize = 25) {
  return {
    items: ids.map((id) => row(id)),
    page,
    pageSize,
    totalCount,
    totalPages: Math.ceil(totalCount / pageSize),
  };
}

interface Call { method: string; url: string }
let calls: Call[] = [];
type Route = (call: Call, params: URLSearchParams) => Response | Promise<Response | undefined> | undefined;

function mockApi(onList: Route = () => undefined, permissions: Json = VIEW, onBranches?: Route) {
  calls = [];
  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input).replace('/api', '');
      const call: Call = { method: init?.method ?? 'GET', url };
      calls.push(call);
      const [path, query = ''] = url.split('?');
      const params = new URLSearchParams(query);
      if (path === '/Auth/login') return json(200, LOGIN);
      if (path === '/rbac/me/permissions') return json(200, permissions);
      if (path === '/Auth/logout') return new Response(null, { status: 204 });
      if (path === '/Branch') return (await onBranches?.(call, params)) ?? envelope(BRANCHES);
      if (path === '/Student/list') {
        return (await onList(call, params)) ?? envelope(pageOf([1, 2, 3], 1, 3));
      }
      return json(404, { message: 'unmocked ' + url });
    })
  );
}

function Shell() {
  const { status } = useAuth();
  return status === 'authenticated' ? <StudentsPage /> : <LoginPage />;
}

async function openScreen() {
  const user = userEvent.setup();
  render(
    <AuthProvider>
      <Shell />
    </AuthProvider>
  );
  await user.type(screen.getByLabelText('Username'), 'accountant-a');
  await user.type(screen.getByLabelText('Password'), 'pw');
  await user.click(screen.getByRole('button', { name: 'Sign in' }));
  return user;
}

const listCalls = () => calls.filter((c) => c.url.startsWith('/Student/list'));
const lastParams = () => { const all = listCalls(); return new URLSearchParams(all[all.length - 1].url.split('?')[1]); };
/** The table appears only once data has loaded, so lookups that wait must wait for the table too. */
const table = () => ({
  findByText: async (text: string) => within(await screen.findByTestId('students-table')).findByText(text),
  getByText: (text: string) => within(screen.getByTestId('students-table')).getByText(text),
  getAllByText: (text: string) => within(screen.getByTestId('students-table')).getAllByText(text),
  queryByText: (text: string) => {
    const el = screen.queryByTestId('students-table');
    return el ? within(el).queryByText(text) : null;
  },
});
const cards = () => within(screen.getByTestId('students-cards'));

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('access', () => {
  it('shows no screen and calls no student API without the backend student.view permission', async () => {
    mockApi(() => undefined, [{ code: 'attendance.mark', globalGrant: true, tenantGrant: false }]);
    await openScreen();
    expect(await screen.findByText(/Students is not available to your account/)).toBeTruthy();
    expect(listCalls()).toHaveLength(0);
    expect(calls.filter((c) => c.url === '/Branch')).toHaveLength(0);
  });

  it('does not use the role name to decide: a STUDENT-like or ACCOUNTANT-like login without the grant sees nothing', async () => {
    mockApi(() => undefined, []);
    await openScreen();
    expect(await screen.findByText(/not available to your account/)).toBeTruthy();
    expect(listCalls()).toHaveLength(0);
  });
});

describe('list', () => {
  it('shows a loading state, then real rows from the real endpoint in a table and in mobile cards', async () => {
    let release: (r: Response) => void = () => undefined;
    mockApi(() => new Promise<Response>((resolve) => { release = resolve; }));
    await openScreen();

    expect(await screen.findByText('Loading students…')).toBeTruthy();
    release(envelope(pageOf([1, 2, 3], 1, 3)));

    const t = table();
    expect(await t.findByText('MCH-0001')).toBeTruthy();
    expect(t.getByText('Student 2')).toBeTruthy();
    expect(t.getAllByText('Main Campus')).toHaveLength(3);
    expect(t.getAllByText('R-101')).toHaveLength(3);
    expect(t.getAllByText('B-2')).toHaveLength(3);
    expect(t.getAllByText('Active')).toHaveLength(3);
    // The same rows exist as cards for narrow screens.
    expect(cards().getAllByRole('listitem')).toHaveLength(3);
    expect(cards().getByText('Student 3')).toBeTruthy();
    expect(screen.getByTestId('students-range').textContent).toBe('Showing 1–3 of 3');
    expect(listCalls()).toHaveLength(1);
    expect(lastParams().get('page')).toBe('1');
    expect(lastParams().get('pageSize')).toBe('25');
    expect(lastParams().has('search')).toBe(false);
    expect(lastParams().has('branchId')).toBe(false);
    expect(lastParams().has('isActive')).toBe(false);
  });

  it('never shows contact data, even if the server sends it', async () => {
    mockApi();
    await openScreen();
    await table().findByText('MCH-0001');
    const text = document.body.textContent ?? '';
    for (const secret of ['9876543210', 'private@example.test', '12 Secret Street']) expect(text).not.toContain(secret);
    expect(document.body.innerHTML).not.toContain('9876543210');
    for (const header of ['Mobile', 'Email', 'Address', 'Phone']) expect(screen.queryByText(header)).toBeNull();
  });

  it('shows inactive status and dashes for unresolved names', async () => {
    mockApi(() =>
      envelope({
        items: [row(1, { isActive: false, roomNumber: null, bedNumber: null, branchName: null, branchId: 77 })],
        page: 1, pageSize: 25, totalCount: 1, totalPages: 1,
      })
    );
    await openScreen();
    const t = table();
    expect(await t.findByText('Inactive')).toBeTruthy();
    expect(t.getByText('Branch #77')).toBeTruthy();
    expect(t.getAllByText('—')).toHaveLength(2);
  });

  it('says the branch filter narrows the list and does not claim branch-restricted access', async () => {
    mockApi();
    await openScreen();
    await table().findByText('MCH-0001');
    const text = document.body.textContent ?? '';
    expect(text).toMatch(/only narrow this list; they do not limit/);
    expect(text).not.toMatch(/your branch|assigned branch|restricted to/i);
  });
});

describe('search and filters', () => {
  it('searches on the server by name or code with a trimmed value, resets to page 1 and ignores blank input', async () => {
    mockApi((_c, p) => {
      if (p.get('search') === 'asha') return envelope(pageOf([7], 1, 1));
      return undefined;
    });
    const user = await openScreen();
    await table().findByText('MCH-0001');

    await user.type(screen.getByLabelText('Search by name or code'), '  asha  ');
    await waitFor(() => expect(lastParams().get('search')).toBe('asha'));
    expect(await table().findByText('MCH-0007')).toBeTruthy();
    expect(table().queryByText('MCH-0001')).toBeNull();
    expect(lastParams().get('page')).toBe('1');
    // Typing did not fire a request per keystroke.
    expect(listCalls().length).toBeLessThanOrEqual(3);

    await user.clear(screen.getByLabelText('Search by name or code'));
    await user.type(screen.getByLabelText('Search by name or code'), '   ');
    await waitFor(() => expect(lastParams().has('search')).toBe(false));
  });

  it('filters by branch and by status through the server and combines them', async () => {
    mockApi((_c, p) => {
      if (p.get('branchId') === '2' && p.get('isActive') === 'false') return envelope(pageOf([9], 1, 1));
      return undefined;
    });
    const user = await openScreen();
    await table().findByText('MCH-0001');
    const branch = screen.getByLabelText('Branch') as HTMLSelectElement;
    await waitFor(() => expect(branch.disabled).toBe(false));
    expect(within(branch).getByText('Annexe (inactive)')).toBeTruthy();

    await user.selectOptions(branch, '2');
    await waitFor(() => expect(lastParams().get('branchId')).toBe('2'));
    await user.selectOptions(screen.getByLabelText('Status'), 'inactive');
    await waitFor(() => expect(lastParams().get('isActive')).toBe('false'));
    expect(await table().findByText('MCH-0009')).toBeTruthy();

    await user.selectOptions(screen.getByLabelText('Status'), 'active');
    await waitFor(() => expect(lastParams().get('isActive')).toBe('true'));
    await user.selectOptions(screen.getByLabelText('Status'), 'all');
    await waitFor(() => expect(lastParams().has('isActive')).toBe(false));
  });

  it('shows a filtered empty state with a way back, and a different one when there are no students at all', async () => {
    mockApi((_c, p) =>
      envelope({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0, ...(p.get('search') ? {} : {}) })
    );
    const user = await openScreen();
    expect((await screen.findByTestId('students-empty')).textContent).toContain('There are no students yet.');

    await user.selectOptions(screen.getByLabelText('Status'), 'inactive');
    await waitFor(() => expect(screen.getByTestId('students-empty').textContent).toContain('No students match these filters.'));
    await user.click(within(screen.getByTestId('students-empty')).getByRole('button', { name: 'Clear filters' }));
    await waitFor(() => expect(lastParams().has('isActive')).toBe(false));
    expect((screen.getByLabelText('Status') as HTMLSelectElement).value).toBe('all');
  });

  it('keeps working when the branch list cannot be loaded', async () => {
    mockApi(undefined, VIEW, () => json(500, { message: 'boom' }));
    await openScreen();
    expect(await table().findByText('MCH-0001')).toBeTruthy();
    expect(await screen.findByText(/branch filter is unavailable/)).toBeTruthy();
  });
});

describe('pagination', () => {
  const PAGES: Record<string, ReturnType<typeof pageOf>> = {
    '1': pageOf([1, 2], 1, 52, 25),
    '2': pageOf([26, 27], 2, 52, 25),
    '3': pageOf([51, 52], 3, 52, 25),
  };

  it('moves between pages with the server, shows the range and disables the ends', async () => {
    mockApi((_c, p) => envelope(PAGES[p.get('page') ?? '1']));
    const user = await openScreen();
    await table().findByText('MCH-0001');
    expect(screen.getByTestId('students-range').textContent).toBe('Showing 1–2 of 52');
    expect(screen.getByTestId('students-page').textContent).toBe('Page 1 of 3');
    expect((screen.getByRole('button', { name: /Previous/ }) as HTMLButtonElement).disabled).toBe(true);

    await user.click(screen.getByRole('button', { name: /Next/ }));
    expect(await table().findByText('MCH-0026')).toBeTruthy();
    expect(lastParams().get('page')).toBe('2');
    expect(screen.getByTestId('students-range').textContent).toBe('Showing 26–27 of 52');

    await user.click(screen.getByRole('button', { name: /Next/ }));
    expect(await table().findByText('MCH-0052')).toBeTruthy();
    expect((screen.getByRole('button', { name: /Next/ }) as HTMLButtonElement).disabled).toBe(true);

    await user.click(screen.getByRole('button', { name: /Previous/ }));
    expect(await table().findByText('MCH-0026')).toBeTruthy();
  });

  it('returns to page 1 when a filter changes', async () => {
    mockApi((_c, p) => envelope(PAGES[p.get('page') ?? '1']));
    const user = await openScreen();
    await table().findByText('MCH-0001');
    await user.click(screen.getByRole('button', { name: /Next/ }));
    await table().findByText('MCH-0026');

    await user.selectOptions(screen.getByLabelText('Status'), 'active');
    await waitFor(() => expect(lastParams().get('page')).toBe('1'));
    expect(lastParams().get('isActive')).toBe('true');
  });

  it('moves to the last real page when the list shrank and the requested page no longer exists', async () => {
    mockApi((_c, p) => {
      if (p.get('page') === '3') return envelope({ items: [], page: 3, pageSize: 25, totalCount: 30, totalPages: 2 });
      if (p.get('page') === '2') return envelope(pageOf([26], 2, 30, 25));
      return envelope(PAGES['1']);
    });
    const user = await openScreen();
    await table().findByText('MCH-0001');
    // Jump straight to page 3 through two Next clicks on a list that claimed 52 rows earlier.
    mockApi((_c, p) => {
      if (p.get('page') === '3') return envelope({ items: [], page: 3, pageSize: 25, totalCount: 30, totalPages: 2 });
      if (p.get('page') === '2') return envelope(pageOf([26], 2, 30, 25));
      return envelope(pageOf([1, 2], 1, 52, 25));
    });
    await user.click(screen.getByRole('button', { name: /Next/ }));
    await table().findByText('MCH-0026');
    await user.click(screen.getByRole('button', { name: /Next/ }));
    await waitFor(() => expect(screen.getByTestId('students-page').textContent).toBe('Page 2 of 2'));
  });
});

describe('errors and stale requests', () => {
  it('shows the backend error with a retry that reloads the list', async () => {
    let fail = true;
    mockApi(() => (fail ? json(500, { message: 'The server could not list students.' }) : undefined));
    const user = await openScreen();
    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toContain('The server could not list students.');
    expect(screen.queryByTestId('students-table')).toBeNull();

    fail = false;
    await user.click(within(alert).getByRole('button', { name: 'Try again' }));
    expect(await table().findByText('MCH-0001')).toBeTruthy();
    expect(screen.queryByRole('alert')).toBeNull();
  });

  it('treats 403 as a permission problem: refreshes access, offers no retry and hides the filters', async () => {
    mockApi(() => json(403, { message: 'Forbidden' }));
    await openScreen();
    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toContain('not allowed to view students');
    expect(within(alert).queryByRole('button', { name: 'Try again' })).toBeNull();
    expect(screen.queryByRole('search')).toBeNull();
    await waitFor(() => expect(calls.filter((c) => c.url === '/rbac/me/permissions').length).toBeGreaterThanOrEqual(2));
  });

  it('on 401 the session ends: the app returns to sign-in and no error or data stays on screen', async () => {
    mockApi((c) => (c.url.startsWith('/Student/list') ? json(401, { message: 'expired' }) : undefined));
    // Refresh also fails, so the client ends the session.
    const original = globalThis.fetch;
    vi.stubGlobal('fetch', vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      if (String(input).endsWith('/Auth/refresh')) return json(401, { message: 'no' });
      return original(input, init);
    }));
    await openScreen();
    expect(await screen.findByLabelText('Username')).toBeTruthy();
    expect(screen.queryByTestId('students-table')).toBeNull();
  });

  it('ignores a slow response of an older search when a newer one has been answered', async () => {
    const resolvers: Record<string, (r: Response) => void> = {};
    mockApi((_c, p) => {
      const key = p.get('search') ?? '';
      if (key === 'old' || key === 'new') return new Promise<Response>((resolve) => { resolvers[key] = resolve; });
      return undefined;
    });
    const user = await openScreen();
    await table().findByText('MCH-0001');

    const input = screen.getByLabelText('Search by name or code');
    await user.type(input, 'old');
    await waitFor(() => expect(resolvers.old).toBeDefined());
    await user.clear(input);
    await user.type(input, 'new');
    await waitFor(() => expect(resolvers.new).toBeDefined());

    resolvers.new(envelope(pageOf([20], 1, 1)));
    expect(await table().findByText('MCH-0020')).toBeTruthy();
    resolvers.old(envelope(pageOf([10], 1, 1)));
    await new Promise((r) => setTimeout(r, 50));
    expect(table().queryByText('MCH-0010')).toBeNull();
    expect(table().getByText('MCH-0020')).toBeTruthy();
  });
});

describe('tenant isolation in the client', () => {
  it('sends no tenant or role information of its own: only paging and filters', async () => {
    mockApi();
    await openScreen();
    await table().findByText('MCH-0001');
    const keys = [...lastParams().keys()].sort();
    expect(keys).toEqual(['page', 'pageSize']);
    expect(listCalls().every((c) => c.method === 'GET')).toBe(true);
    expect(JSON.stringify(calls)).not.toMatch(/tenant/i);
  });
});
