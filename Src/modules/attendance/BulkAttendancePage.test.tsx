import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthProvider, useAuth } from '../../core/auth/AuthContext';
import { LoginPage } from '../auth/LoginPage';
import { BulkAttendancePage } from './BulkAttendancePage';

type Json = unknown;
const json = (status: number, body?: Json) =>
  new Response(body === undefined ? null : JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
const envelope = (data: Json) => json(200, { success: true, message: 'ok', data });

const LOGIN = { token: 'a.b.c', refreshToken: 'r1', username: 'warden-a', userId: 7, tenantId: 1, roleId: 3 };
const MARK = [{ code: 'attendance.mark', globalGrant: true, tenantGrant: false }];

const BRANCHES = [
  { branchId: 1, tenantId: 1, hostelId: 10, branchCode: 'MAIN', branchName: 'Main Campus', isActive: true, isMainBranch: true },
  { branchId: 2, tenantId: 1, hostelId: 10, branchCode: 'ANX', branchName: 'Annexe', isActive: true, isMainBranch: false },
  { branchId: 3, tenantId: 1, hostelId: null, branchCode: 'NOH', branchName: 'No Hostel', isActive: true, isMainBranch: false },
  { branchId: 4, tenantId: 1, hostelId: 10, branchCode: 'OLD', branchName: 'Closed', isActive: false, isMainBranch: false },
];

const student = (id: number) => ({ studentId: id, studentCode: `MCH-${id}`, fullName: `Student ${id}`, roomId: null, bedId: null });
const pendingOf = (branchId: number, ids: number[], marked = 0) => ({
  branchId,
  date: '2026-12-18T00:00:00',
  timeZone: 'Asia/Kolkata',
  eligibleStudents: ids.length + marked,
  markedCount: marked,
  pendingCount: ids.length,
  students: ids.map(student),
});

interface Call { method: string; url: string; body?: any }
let calls: Call[] = [];
type Route = (call: Call) => Response | Promise<Response | undefined> | undefined;

function mockApi(overrides: Route = () => undefined, permissions: Json = MARK) {
  calls = [];
  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const call: Call = {
        method: init?.method ?? 'GET',
        url: String(input).replace('/api', ''),
        body: init?.body ? JSON.parse(String(init.body)) : undefined,
      };
      calls.push(call);
      const custom = await overrides(call);
      if (custom) return custom;
      if (call.url === '/Auth/login') return json(200, LOGIN);
      if (call.url === '/rbac/me/permissions') return json(200, permissions);
      if (call.url === '/Branch') return envelope(BRANCHES);
      if (call.url === '/Auth/logout') return new Response(null, { status: 204 });
      return json(404, { message: 'unmocked ' + call.url });
    })
  );
}

function Shell() {
  const { status } = useAuth();
  return status === 'authenticated' ? <BulkAttendancePage /> : <LoginPage />;
}

async function openScreen() {
  const user = userEvent.setup();
  render(
    <AuthProvider>
      <Shell />
    </AuthProvider>
  );
  await user.type(screen.getByLabelText('Username'), 'warden-a');
  await user.type(screen.getByLabelText('Password'), 'pw');
  await user.click(screen.getByRole('button', { name: 'Sign in' }));
  return user;
}

async function pickBranch(user: ReturnType<typeof userEvent.setup>, id: string) {
  const select = await screen.findByLabelText('Branch');
  await waitFor(() => expect((select as HTMLSelectElement).disabled).toBe(false));
  await user.selectOptions(select, id);
}

const callsTo = (method: string, url: string) => calls.filter((c) => c.method === method && c.url === url);
const marks = (name: string) => within(screen.getByRole('group', { name: `Attendance for ${name}` }));
const text = (testId: string) => screen.getByTestId(testId).textContent ?? '';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});
beforeEach(() => {
  /* storage is irrelevant here: the app never uses it (covered by the auth tests) */
});

describe('access', () => {
  it('shows no screen and calls no attendance API without the backend attendance.mark permission', async () => {
    mockApi(() => undefined, []);
    await openScreen();
    expect(await screen.findByText(/not available to your account/)).toBeTruthy();
    expect(callsTo('GET', '/Branch')).toHaveLength(0);
  });
});

describe('branches and pending list', () => {
  it('lists real branches, disables unusable ones, and loads nothing until a branch is chosen', async () => {
    mockApi();
    await openScreen();
    const select = (await screen.findByLabelText('Branch')) as HTMLSelectElement;
    await waitFor(() => expect(select.disabled).toBe(false));
    const options = [...select.options].map((o) => ({ label: o.textContent, disabled: o.disabled }));
    expect(options.find((o) => o.label?.startsWith('Main Campus'))!.disabled).toBe(false);
    expect(options.find((o) => o.label?.includes('no hostel linked'))!.disabled).toBe(true);
    expect(options.find((o) => o.label?.includes('inactive'))!.disabled).toBe(true);
    expect(calls.some((c) => c.url.startsWith('/Attendance/pending'))).toBe(false);
  });

  it('loads pending students for the branch, shows the hostel-local date, and selects nobody', async () => {
    mockApi((c) => (c.url === '/Attendance/pending/branch/1' ? envelope(pendingOf(1, [1, 2, 3], 4)) : undefined));
    const user = await openScreen();
    await pickBranch(user, '1');
    expect(await screen.findByText('Student 1')).toBeTruthy();
    expect(text('attendance-date')).toMatch(/18 Dec,? 2026/);
    expect(screen.getByText('Asia/Kolkata')).toBeTruthy();
    expect(text('pending-count')).toBe('3');
    expect(text('selection-summary')).toContain('0 Present');
    expect(text('selection-summary')).toContain('0 Absent');
    for (const name of ['Student 1', 'Student 2', 'Student 3']) {
      for (const b of marks(name).getAllByRole('button')) expect(b.getAttribute('aria-pressed')).toBe('false');
    }
    expect((screen.getByRole('button', { name: 'Review and save' }) as HTMLButtonElement).disabled).toBe(true);
  });

  it('shows an empty state when nobody is pending', async () => {
    mockApi((c) => (c.url === '/Attendance/pending/branch/1' ? envelope(pendingOf(1, [], 5)) : undefined));
    const user = await openScreen();
    await pickBranch(user, '1');
    expect(await screen.findByText(/No pending students/)).toBeTruthy();
  });

  it('shows the backend reason when pending cannot load (409)', async () => {
    mockApi((c) =>
      c.url === '/Attendance/pending/branch/2'
        ? json(409, { Success: false, Message: 'Pending attendance requires an active branch linked to an active hostel.', ErrorCode: 'BUSINESS_RULE' })
        : undefined
    );
    const user = await openScreen();
    await pickBranch(user, '2');
    expect((await screen.findByRole('alert')).textContent).toContain('requires an active branch');
  });
});

describe('marking and submitting', () => {
  const pendingRoute = (calls_: { n: number }, ids: number[][]): Route => (c) => {
    if (c.url === '/Attendance/pending/branch/1') {
      const list = ids[Math.min(calls_.n, ids.length - 1)];
      calls_.n += 1;
      return envelope(pendingOf(1, list));
    }
    return undefined;
  };

  it('counts explicit selections, requires confirmation, submits exactly the selected entries and refreshes pending', async () => {
    const counter = { n: 0 };
    mockApi((c) => {
      if (c.method === 'POST' && c.url === '/Attendance/mark/bulk')
        return envelope({ branchId: 1, date: '2026-12-18T00:00:00', markedCount: 2, presentCount: 1, absentCount: 1, attendanceIds: [5, 6] });
      return pendingRoute(counter, [[1, 2, 3], [3]])(c);
    });
    const user = await openScreen();
    await pickBranch(user, '1');
    await screen.findByText('Student 1');

    await user.click(marks('Student 1').getByRole('button', { name: 'Present' }));
    await user.click(marks('Student 2').getByRole('button', { name: 'Absent' }));
    expect(text('selection-summary')).toContain('1 Present');
    expect(text('selection-summary')).toContain('1 Absent');
    expect(text('selection-summary')).toContain('2 of 3 selected');
    expect(marks('Student 3').getByRole('button', { name: 'Absent' }).getAttribute('aria-pressed')).toBe('false');

    await user.click(screen.getByRole('button', { name: 'Review and save' }));
    expect(callsTo('POST', '/Attendance/mark/bulk')).toHaveLength(0); // not yet: needs confirmation
    expect(screen.getByRole('group', { name: 'Confirm attendance' }).textContent).toContain('1 Present');
    await user.click(screen.getByRole('button', { name: 'Confirm and save' }));

    await waitFor(() => expect(screen.getByRole('status').textContent).toContain('2 marked (1 present, 1 absent)'));
    const post = callsTo('POST', '/Attendance/mark/bulk');
    expect(post).toHaveLength(1);
    expect(post[0].body).toEqual({ branchId: 1, entries: [{ studentId: 1, isPresent: true }, { studentId: 2, isPresent: false }] });
    expect(callsTo('GET', '/Attendance/pending/branch/1')).toHaveLength(2); // refreshed after success
    await waitFor(() => expect(screen.queryByText('Student 1')).toBeNull());
    expect(screen.getByText('Student 3')).toBeTruthy();
    expect(text('selection-summary')).toContain('0 Present');
  });

  it('prevents duplicate submissions while a save is in flight', async () => {
    let release!: () => void;
    const gate = new Promise<void>((r) => (release = r));
    const counter = { n: 0 };
    mockApi(async (c) => {
      if (c.method === 'POST' && c.url === '/Attendance/mark/bulk') {
        await gate;
        return envelope({ branchId: 1, date: '2026-12-18T00:00:00', markedCount: 1, presentCount: 1, absentCount: 0, attendanceIds: [1] });
      }
      return pendingRoute(counter, [[1, 2]])(c);
    });
    const user = await openScreen();
    await pickBranch(user, '1');
    await screen.findByText('Student 1');
    await user.click(marks('Student 1').getByRole('button', { name: 'Present' }));
    await user.click(screen.getByRole('button', { name: 'Review and save' }));
    const confirm = screen.getByRole('button', { name: 'Confirm and save' });
    await user.click(confirm);
    await user.click(confirm);
    await user.dblClick(confirm);
    expect((screen.getByRole('button', { name: /Saving/ }) as HTMLButtonElement).disabled).toBe(true);
    release();
    await waitFor(() => expect(screen.getByRole('status')).toBeTruthy());
    expect(callsTo('POST', '/Attendance/mark/bulk')).toHaveLength(1);
  });

  it('blocks a batch over 500 and tells the user to split it', async () => {
    const ids = Array.from({ length: 501 }, (_, i) => i + 1);
    mockApi((c) => (c.url === '/Attendance/pending/branch/1' ? envelope(pendingOf(1, ids)) : undefined));
    const user = await openScreen();
    await pickBranch(user, '1');
    await screen.findByText('Student 1');
    await user.click(screen.getByRole('button', { name: 'Mark all Present' }));
    expect(text('selection-summary')).toContain('500 of 501 selected'); // capped
    expect((screen.getByRole('button', { name: 'Review and save' }) as HTMLButtonElement).disabled).toBe(false);
    await user.click(marks('Student 501').getByRole('button', { name: 'Absent' }));
    expect(screen.getByText(/at most 500 students/)).toBeTruthy();
    expect((screen.getByRole('button', { name: 'Review and save' }) as HTMLButtonElement).disabled).toBe(true);
  });

  async function failWith(response: Response, after: number[]) {
    const counter = { n: 0 };
    mockApi((c) => {
      if (c.method === 'POST' && c.url === '/Attendance/mark/bulk') return response.clone();
      return pendingRoute(counter, [[1, 2], after])(c);
    });
    const user = await openScreen();
    await pickBranch(user, '1');
    await screen.findByText('Student 1');
    await user.click(marks('Student 1').getByRole('button', { name: 'Present' }));
    await user.click(marks('Student 2').getByRole('button', { name: 'Absent' }));
    await user.click(screen.getByRole('button', { name: 'Review and save' }));
    await user.click(screen.getByRole('button', { name: 'Confirm and save' }));
    return user;
  }

  it('409: shows the backend reason, saves nothing, refreshes the list and drops stale selections', async () => {
    await failWith(json(409, { Success: false, Message: 'Attendance is already marked for one or more selected students today.', ErrorCode: 'BUSINESS_RULE' }), [2]);
    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toContain('already marked');
    expect(alert.textContent).toContain('Nothing was saved');
    await waitFor(() => expect(screen.queryByText('Student 1')).toBeNull());
    expect(text('selection-summary')).toContain('0 Present');
    expect(text('selection-summary')).toContain('1 Absent'); // Student 2 is still pending, selection kept
    expect(callsTo('GET', '/Attendance/pending/branch/1')).toHaveLength(2);
  });

  it('400: shows the validation message and keeps the selections for correction', async () => {
    await failWith(json(400, { title: 'One or more validation errors occurred.', errors: { Entries: ['The field Entries must be a string or collection type with a maximum length of 500.'] } }), [1, 2]);
    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toContain('maximum length of 500');
    expect(text('selection-summary')).toContain('1 Present');
  });

  it('403: shows a permission message, refreshes permissions, saves nothing', async () => {
    await failWith(json(403), [1, 2]);
    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toContain('do not have permission');
    await waitFor(() => expect(callsTo('GET', '/rbac/me/permissions').length).toBeGreaterThanOrEqual(2));
  });

  it('401: the session ends and the user returns to sign-in', async () => {
    const counter = { n: 0 };
    mockApi((c) => {
      if (c.method === 'POST' && c.url === '/Attendance/mark/bulk') return json(401);
      if (c.url === '/Auth/refresh') return json(401);
      return pendingRoute(counter, [[1, 2]])(c);
    });
    const user = await openScreen();
    await pickBranch(user, '1');
    await screen.findByText('Student 1');
    await user.click(marks('Student 1').getByRole('button', { name: 'Present' }));
    await user.click(screen.getByRole('button', { name: 'Review and save' }));
    await user.click(screen.getByRole('button', { name: 'Confirm and save' }));
    expect(await screen.findByRole('form', { name: 'Sign in' })).toBeTruthy();
    expect(screen.getByRole('status').textContent).toContain('session has expired');
  });

  it('ignores a slow response for a previously selected branch', async () => {
    let releaseOne!: () => void;
    const slow = new Promise<void>((r) => (releaseOne = r));
    mockApi(async (c) => {
      if (c.url === '/Attendance/pending/branch/1') {
        await slow;
        return envelope(pendingOf(1, [1]));
      }
      if (c.url === '/Attendance/pending/branch/2') return envelope(pendingOf(2, [22]));
      return undefined;
    });
    const user = await openScreen();
    await pickBranch(user, '1');
    await user.selectOptions(screen.getByLabelText('Branch'), '2');
    await screen.findByText('Student 22');
    releaseOne();
    await new Promise((r) => setTimeout(r, 20));
    expect(screen.queryByText('Student 1')).toBeNull();
    expect(screen.getByText('Student 22')).toBeTruthy();
  });
});
