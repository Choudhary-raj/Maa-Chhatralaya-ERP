import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { AlertTriangle, CalendarDays, ClipboardCheck, Loader2, RefreshCw, ShieldAlert } from 'lucide-react';
import { ApiError, createAttendanceApi, type BranchDto } from '../../core/api';
import { useAuth } from '../../core/auth/AuthContext';
import { PermissionGate } from '../../core/components/PermissionGate';
import { defaultBranchId, reconcileToday, type TodayFigures } from './attendanceToday';
import { branchUnavailableReason, formatLocalDate } from './bulkAttendance';

type Problem = { kind: 'forbidden' | 'error'; text: string } | null;

function toProblem(e: unknown, what: string): Problem {
  if (e instanceof ApiError && e.status === 403) {
    return { kind: 'forbidden', text: `The server did not allow ${what} for your account.` };
  }
  return { kind: 'error', text: e instanceof ApiError ? e.message : 'Something went wrong. Please try again.' };
}

function Figure({ label, value, tone, testId }: { label: string; value: number; tone?: string; testId: string }) {
  return (
    <div>
      <div className="text-[11px] text-slate-500">{label}</div>
      <div className={`text-xl font-bold ${tone ?? 'text-slate-900'}`} data-testid={testId}>
        {value}
      </div>
    </div>
  );
}

function AttendanceTodayContent({ onOpenBulk }: { onOpenBulk: () => void }) {
  const { api, refreshPermissions, hasPermission } = useAuth();
  const attendanceApi = useMemo(() => createAttendanceApi(api), [api]);

  const [branches, setBranches] = useState<BranchDto[] | null>(null);
  const [branchesProblem, setBranchesProblem] = useState<Problem>(null);
  const [branchId, setBranchId] = useState<number | null>(null);

  const [figures, setFigures] = useState<TodayFigures | null>(null);
  const [loading, setLoading] = useState(false);
  const [problem, setProblem] = useState<Problem>(null);
  const seq = useRef(0); // ignores responses of an older selection

  const loadFigures = useCallback(
    async (id: number) => {
      const mine = ++seq.current;
      setLoading(true);
      setProblem(null);
      setFigures(null);
      try {
        const [summary, pending] = await Promise.all([attendanceApi.getBranchSummary(id), attendanceApi.getPending(id)]);
        if (mine !== seq.current) return;
        setFigures(reconcileToday(id, summary, pending));
      } catch (e) {
        if (mine !== seq.current) return;
        if (e instanceof ApiError && e.status === 401) return; // the session ended; the app returns to sign-in
        if (e instanceof ApiError && e.status === 403) void refreshPermissions();
        setProblem(toProblem(e, "today's attendance"));
      } finally {
        if (mine === seq.current) setLoading(false);
      }
    },
    [attendanceApi, refreshPermissions]
  );

  const loadBranches = useCallback(async () => {
    setBranchesProblem(null);
    try {
      const list = await attendanceApi.listBranches();
      setBranches(list);
      const first = defaultBranchId(list);
      setBranchId(first);
      if (first !== null) void loadFigures(first);
    } catch (e) {
      if (e instanceof ApiError && e.status === 401) return;
      setBranches([]);
      setBranchesProblem(toProblem(e, 'the branch list'));
    }
  }, [attendanceApi, loadFigures]);

  useEffect(() => {
    void loadBranches();
    return () => {
      seq.current += 1;
    };
  }, [loadBranches]);

  const onBranchChange = (value: string) => {
    const id = value ? Number(value) : null;
    setBranchId(id);
    if (id === null) {
      seq.current += 1;
      setFigures(null);
      setProblem(null);
      setLoading(false);
      return;
    }
    void loadFigures(id);
  };

  const canMark = hasPermission('attendance.mark');

  return (
    <section aria-label="Attendance today" className="rounded-xl border border-slate-200 bg-white p-4">
      <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
        <h3 className="flex items-center gap-1.5 text-sm font-semibold text-slate-800">
          <ClipboardCheck className="h-4 w-4 text-indigo-600" /> Attendance today
        </h3>
        <div className="flex flex-wrap gap-2">
          {branchId !== null && (
            <button
              type="button"
              onClick={() => void loadFigures(branchId)}
              disabled={loading}
              className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 px-2.5 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-60"
            >
              <RefreshCw className={`h-3.5 w-3.5 ${loading ? 'animate-spin' : ''}`} /> Refresh
            </button>
          )}
          {canMark && (
            <button
              type="button"
              onClick={onOpenBulk}
              className="rounded-lg bg-indigo-600 px-3 py-1.5 text-xs font-semibold text-white"
            >
              Open Bulk Attendance
            </button>
          )}
        </div>
      </div>

      {branches === null && !branchesProblem && (
        <div className="flex items-center gap-2 text-xs text-slate-500">
          <Loader2 className="h-4 w-4 animate-spin" /> Loading branches…
        </div>
      )}

      {branchesProblem && (
        <div role="alert" className="flex items-start gap-2 rounded-lg bg-amber-50 p-3 text-xs text-amber-900">
          {branchesProblem.kind === 'forbidden' ? (
            <ShieldAlert className="mt-0.5 h-4 w-4 shrink-0" />
          ) : (
            <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" />
          )}
          <span>
            {branchesProblem.text}{' '}
            <button type="button" onClick={() => void loadBranches()} className="font-semibold underline">
              Retry
            </button>
          </span>
        </div>
      )}

      {branches !== null && !branchesProblem && branches.length === 0 && (
        <p className="text-xs text-slate-500">No branches found for your organisation.</p>
      )}

      {branches !== null && branches.length > 0 && (
        <>
          <label htmlFor="today-branch" className="mb-1 block text-xs font-medium text-slate-700">
            Branch
          </label>
          <select
            id="today-branch"
            value={branchId ?? ''}
            onChange={(e) => onBranchChange(e.target.value)}
            className="mb-3 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-indigo-500 sm:w-72"
          >
            <option value="">Select a branch</option>
            {branches.map((branch) => {
              const reason = branchUnavailableReason(branch);
              return (
                <option key={branch.branchId} value={branch.branchId} disabled={reason !== null}>
                  {branch.branchName} ({branch.branchCode}){reason ? ` — ${reason}` : ''}
                </option>
              );
            })}
          </select>

          {branchId === null && (
            <p className="text-xs text-slate-500">No branch is available for attendance. Choose one when it is.</p>
          )}

          {loading && (
            <div className="flex items-center gap-2 text-xs text-slate-500">
              <Loader2 className="h-4 w-4 animate-spin" /> Loading today's attendance…
            </div>
          )}

          {problem && (
            <div role="alert" className="flex items-start gap-2 rounded-lg bg-rose-50 p-3 text-xs text-rose-800">
              <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" />
              <span>
                {problem.text}{' '}
                {branchId !== null && (
                  <button type="button" onClick={() => void loadFigures(branchId)} className="font-semibold underline">
                    Retry
                  </button>
                )}
              </span>
            </div>
          )}

          {figures && !figures.ok && (
            <div role="alert" className="flex items-start gap-2 rounded-lg bg-amber-50 p-3 text-xs text-amber-900">
              <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" />
              <span>
                {figures.reason} Refresh to try again.
              </span>
            </div>
          )}

          {figures && figures.ok && (
            <div className="space-y-3">
              <div className="flex flex-wrap items-center gap-x-3 gap-y-0.5 text-xs text-slate-600">
                <span className="inline-flex items-center gap-1">
                  <CalendarDays className="h-3.5 w-3.5" />
                  <span data-testid="today-date">{formatLocalDate(figures.date)}</span>
                </span>
                <span data-testid="today-timezone">Hostel time zone: {figures.timeZone}</span>
              </div>
              <div>
                <div className="mb-1 text-[11px] font-semibold uppercase tracking-wide text-slate-400">
                  Marked records
                </div>
                <div className="grid grid-cols-3 gap-3">
                  <Figure label="Present" value={figures.present} tone="text-emerald-700" testId="today-present" />
                  <Figure label="Absent" value={figures.absent} tone="text-rose-700" testId="today-absent" />
                  <Figure label="Total marked" value={figures.totalMarked} testId="today-marked" />
                </div>
              </div>
              <div>
                <div className="mb-1 text-[11px] font-semibold uppercase tracking-wide text-slate-400">
                  Students
                </div>
                <div className="grid grid-cols-3 gap-3">
                  <Figure label="Eligible" value={figures.eligible} testId="today-eligible" />
                  <Figure label="Pending" value={figures.pending} tone="text-amber-700" testId="today-pending" />
                </div>
                <p className="mt-1 text-[11px] text-slate-400">Pending students are not marked yet; they are not counted as absent.</p>
              </div>
            </div>
          )}
        </>
      )}
    </section>
  );
}

/** Today's attendance for a branch. Shown only with the backend-granted attendance.view permission; the backend still authorizes every call. */
export function AttendanceTodayCard({ onOpenBulk }: { onOpenBulk: () => void }) {
  return (
    <PermissionGate code="attendance.view" fallback={null}>
      <AttendanceTodayContent onOpenBulk={onOpenBulk} />
    </PermissionGate>
  );
}
