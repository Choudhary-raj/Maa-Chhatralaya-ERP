import { cleanup, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuthProvider, useAuth } from '../../core/auth/AuthContext';
import { LoginPage } from '../auth/LoginPage';
import { HomePage } from './HomePage';

const json = (status: number, body?: unknown) =>
  new Response(body === undefined ? null : JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
const envelope = (data: unknown) => json(200, { success: true, message: 'ok', data });
const grant = (...codes: string[]) => codes.map((code) => ({ code, globalGrant: true, tenantGrant: false }));

const LOGIN = { token: 'a.b.c', refreshToken: 'r1', username: 'warden-a', userId: 7, tenantId: 1, roleId: 3 };
const BRANCHES = [
  { branchId: 1, tenantId: 1, hostelId: 10, branchCode: 'MAIN', branchName: 'Main Campus', isActive: true, isMainBranch: true },
  { branchId: 2, tenantId: 1, hostelId: 10, branchCode: 'ANX', branchName: 'Annexe', isActive: true, isMainBranch: false },
];
const summaryOf = (branchId: number, over: Record<string, unknown> = {}) => ({
  branchId, presentCount: 7, absentCount: 2, totalMarked: 9, markedAttendancePercentage: 77.78,
  markedAttendancePercentageLabel: 'Marked Attendance Percentage', date: '2026-12-18T00:00:00', ...over,
});
const pendingOf = (branchId: number, over: Record<string, unknown> = {}) => ({
  branchId, date: '2026-12-18T00:00:00', timeZone: 'Asia/Kolkata', eligibleStudents: 12, markedCount: 9, pendingCount: 3,
  students: [], ...over,
});

let calls: { method: string; url: string }[] = [];
type Route = (url: string) => Response | undefined;

function mockApi(perms: unknown, route: Route = () => undefined) {
  calls = [];
  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input).replace('/api', '');
      calls.push({ method: init?.method ?? 'GET', url });
      const custom = route(url);
      if (custom) return custom;
      if (url === '/Auth/login') return json(200, LOGIN);
      if (url === '/rbac/me/permissions') return json(200, perms);
      if (url === '/Branch') return envelope(BRANCHES);
      const id = Number(url.match(/branchId=(\d+)|pending\/branch\/(\d+)/)?.slice(1).find(Boolean));
      if (url.startsWith('/Attendance/analytics/summary')) return envelope(summaryOf(id));
      if (url.startsWith('/Attendance/pending/branch/')) return envelope(pendingOf(id));
      return json(404, { message: 'unmocked ' + url });
    })
  );
}

function Shell({ onOpen }: { onOpen: (id: string) => void }) {
  const { status } = useAuth();
  return status === 'authenticated' ? <HomePage onOpen={onOpen as never} /> : <LoginPage />;
}

async function openHome(onOpen: (id: string) => void = () => undefined) {
  const user = userEvent.setup();
  render(
    <AuthProvider>
      <Shell onOpen={onOpen} />
    </AuthProvider>
  );
  await user.type(screen.getByLabelText('Username'), 'warden-a');
  await user.type(screen.getByLabelText('Password'), 'pw');
  await user.click(screen.getByRole('button', { name: 'Sign in' }));
  return user;
}

const attendanceCalls = () => calls.filter((c) => c.url.startsWith('/Attendance') || c.url === '/Branch');
const text = (id: string) => screen.getByTestId(id).textContent;

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('Attendance today card', () => {
  it('is absent and calls no attendance API without attendance.view (attendance.mark alone is not enough)', async () => {
    mockApi(grant('attendance.mark'));
    await openHome();
    await screen.findByText('Your access');
    expect(screen.queryByRole('region', { name: 'Attendance today' })).toBeNull();
    expect(attendanceCalls()).toHaveLength(0);
  });

  it('shows real figures, hostel date and time zone, with marked and pending counts apart', async () => {
    mockApi(grant('attendance.view'));
    await openHome();
    expect(await screen.findByTestId('today-present')).toBeTruthy();
    expect(text('today-present')).toBe('7');
    expect(text('today-absent')).toBe('2');
    expect(text('today-marked')).toBe('9');
    expect(text('today-eligible')).toBe('12');
    expect(text('today-pending')).toBe('3');
    expect(text('today-date')).toContain('2026');
    expect(text('today-timezone')).toContain('Asia/Kolkata');
    // Loaded the main branch by default.
    expect(calls.some((c) => c.url === '/Attendance/analytics/summary?branchId=1')).toBe(true);
    expect(calls.some((c) => c.url === '/Attendance/pending/branch/1')).toBe(true);
    // No Bulk shortcut without attendance.mark.
    expect(screen.queryByRole('button', { name: 'Open Bulk Attendance' })).toBeNull();
  });

  it('shows no figures when the two responses are for different days', async () => {
    mockApi(grant('attendance.view'), (url) =>
      url.startsWith('/Attendance/analytics/summary') ? envelope(summaryOf(1, { date: '2026-12-17T00:00:00' })) : undefined
    );
    await openHome();
    expect(await screen.findByText(/different days/)).toBeTruthy();
    expect(screen.queryByTestId('today-present')).toBeNull();
    expect(screen.queryByTestId('today-pending')).toBeNull();
  });

  it('shows no figures when the server answers for another branch', async () => {
    mockApi(grant('attendance.view'), (url) =>
      url.startsWith('/Attendance/pending/branch/') ? envelope(pendingOf(2)) : undefined
    );
    await openHome();
    expect(await screen.findByText(/different branch/)).toBeTruthy();
    expect(screen.queryByTestId('today-present')).toBeNull();
  });

  it('reloads for another branch', async () => {
    mockApi(grant('attendance.view'));
    const user = await openHome();
    await screen.findByTestId('today-present');
    await user.selectOptions(screen.getByLabelText('Branch'), '2');
    await waitFor(() => expect(calls.some((c) => c.url === '/Attendance/pending/branch/2')).toBe(true));
  });

  it('explains a 403 from the figures and refreshes permissions', async () => {
    mockApi(grant('attendance.view'), (url) =>
      url.startsWith('/Attendance/analytics/summary') ? json(403, { message: 'Forbidden' }) : undefined
    );
    await openHome();
    expect(await screen.findByText(/did not allow today's attendance/)).toBeTruthy();
    expect(screen.queryByTestId('today-present')).toBeNull();
    await waitFor(() => expect(calls.filter((c) => c.url === '/rbac/me/permissions').length).toBeGreaterThan(1));
  });

  it('explains a 403 from the branch list (role-gated on the backend) without inventing branches', async () => {
    mockApi(grant('attendance.view'), (url) => (url === '/Branch' ? json(403) : undefined));
    await openHome();
    expect(await screen.findByText(/did not allow the branch list/)).toBeTruthy();
    expect(screen.queryByLabelText('Branch')).toBeNull();
    expect(calls.some((c) => c.url.startsWith('/Attendance'))).toBe(false);
  });

  it('shows an empty state when there are no branches', async () => {
    mockApi(grant('attendance.view'), (url) => (url === '/Branch' ? envelope([]) : undefined));
    await openHome();
    expect(await screen.findByText('No branches found for your organisation.')).toBeTruthy();
  });

  it('shows the backend error with a working retry', async () => {
    let fail = true;
    mockApi(grant('attendance.view'), (url) =>
      fail && url.startsWith('/Attendance/pending/branch/') ? json(409, { message: 'Branch is inactive.' }) : undefined
    );
    const user = await openHome();
    expect(await screen.findByText(/Branch is inactive\./)).toBeTruthy();
    fail = false;
    await user.click(screen.getByRole('button', { name: 'Retry' }));
    expect(await screen.findByTestId('today-present')).toBeTruthy();
  });

  it('offers the Bulk Attendance shortcut only with attendance.mark', async () => {
    mockApi(grant('attendance.view', 'attendance.mark'));
    const onOpen = vi.fn();
    const user = await openHome(onOpen);
    await user.click(await screen.findByRole('button', { name: 'Open Bulk Attendance' }));
    expect(onOpen).toHaveBeenCalledWith('bulk_attendance');
  });
});

describe('Your access', () => {
  it('collapses raw permission codes into Technical details and keeps Refresh access', async () => {
    mockApi(grant('attendance.view'));
    await openHome();
    const summary = await screen.findByText('Technical details');
    const details = summary.closest('details')!;
    expect(details.open).toBe(false);
    expect(details.textContent).toContain('attendance.view');
    expect(screen.getByRole('button', { name: 'Refresh access' })).toBeTruthy();
  });
});
