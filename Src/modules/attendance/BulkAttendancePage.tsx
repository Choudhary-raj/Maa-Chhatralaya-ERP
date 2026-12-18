import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { AlertTriangle, CalendarDays, Check, CheckCircle2, Loader2, RefreshCw, ShieldAlert, X } from 'lucide-react';
import {
  ApiError,
  createAttendanceApi,
  type BranchDto,
  type PendingAttendanceDto,
} from '../../core/api';
import { useAuth } from '../../core/auth/AuthContext';
import { PermissionGate } from '../../core/components/PermissionGate';
import {
  MAX_BATCH,
  branchUnavailableReason,
  buildEntries,
  countSelections,
  formatLocalDate,
  markAllPresent,
  pruneSelections,
  toggleMark,
  type Selections,
} from './bulkAttendance';

type Banner = { kind: 'success' | 'error' | 'info'; text: string } | null;

function describeError(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return 'Something went wrong. Please try again.';
}

function BulkAttendanceScreen() {
  const { api, refreshPermissions } = useAuth();
  const attendanceApi = useMemo(() => createAttendanceApi(api), [api]);

  const [branches, setBranches] = useState<BranchDto[] | null>(null);
  const [branchesError, setBranchesError] = useState<string | null>(null);
  const [branchId, setBranchId] = useState<number | null>(null);

  const [pending, setPending] = useState<PendingAttendanceDto | null>(null);
  const [pendingLoading, setPendingLoading] = useState(false);
  const [pendingError, setPendingError] = useState<string | null>(null);

  const [selections, setSelections] = useState<Selections>(new Map());
  const [confirming, setConfirming] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [banner, setBanner] = useState<Banner>(null);

  const submitLock = useRef(false); // synchronous guard: state updates are async, a double click is not
  const loadSeq = useRef(0); // ignores responses of an older branch selection

  const loadBranches = useCallback(async () => {
    setBranchesError(null);
    try {
      setBranches(await attendanceApi.listBranches());
    } catch (e) {
      setBranches([]);
      setBranchesError(describeError(e));
    }
  }, [attendanceApi]);

  useEffect(() => {
    void loadBranches();
  }, [loadBranches]);

  const loadPending = useCallback(
    async (id: number): Promise<PendingAttendanceDto | null> => {
      const seq = ++loadSeq.current;
      setPendingLoading(true);
      setPendingError(null);
      try {
        const data = await attendanceApi.getPending(id);
        if (seq !== loadSeq.current) return null;
        setPending(data);
        setSelections((current) => pruneSelections(current, data.students));
        return data;
      } catch (e) {
        if (seq !== loadSeq.current) return null;
        setPending(null);
        setPendingError(describeError(e));
        return null;
      } finally {
        if (seq === loadSeq.current) setPendingLoading(false);
      }
    },
    [attendanceApi]
  );

  const onBranchChange = (value: string) => {
    if (submitLock.current) return;
    const id = value ? Number(value) : null;
    setBranchId(id);
    setSelections(new Map());
    setConfirming(false);
    setBanner(null);
    setPending(null);
    setPendingError(null);
    loadSeq.current += 1; // invalidate any in-flight load of the previous branch
    if (id === null) {
      setPendingLoading(false);
      return;
    }
    void loadPending(id);
  };

  const students = pending?.students ?? [];
  const counts = countSelections(selections);
  const overLimit = counts.total > MAX_BATCH;
  const confirmable = counts.total > 0 && !overLimit && branchId !== null && pending !== null;
  const canSubmit = confirmable && !submitting && !pendingLoading;
  const branchName = branches?.find((b) => b.branchId === branchId)?.branchName ?? '';

  const submit = async () => {
    if (submitLock.current || !pending || branchId === null) return;
    const entries = buildEntries(pending.students, selections);
    if (entries.length === 0 || entries.length > MAX_BATCH) return;
    submitLock.current = true;
    setSubmitting(true);
    setBanner(null);
    try {
      const result = await attendanceApi.markBulk({ branchId, entries });
      setSelections(new Map());
      setConfirming(false);
      setBanner({
        kind: 'success',
        text: `Attendance saved for ${formatLocalDate(result.date)}: ${result.markedCount} marked (${result.presentCount} present, ${result.absentCount} absent).`,
      });
      await loadPending(branchId);
    } catch (e) {
      setConfirming(false);
      if (e instanceof ApiError && e.status === 401) return; // the session ended; the app returns to sign-in
      if (e instanceof ApiError && e.status === 403) {
        void refreshPermissions();
        setBanner({ kind: 'error', text: 'You do not have permission to mark attendance for this branch. Nothing was saved.' });
      } else if (e instanceof ApiError && (e.status === 409 || e.status === 404)) {
        // Data changed under us (already marked, transferred, deactivated...). Nothing was saved: show the
        // backend's reason and reload the list so the screen reflects the truth.
        setBanner({ kind: 'error', text: `${e.message} Nothing was saved. The list has been refreshed.` });
        await loadPending(branchId);
      } else {
        setBanner({ kind: 'error', text: `${describeError(e)} Nothing was saved.` });
      }
    } finally {
      submitLock.current = false;
      setSubmitting(false);
    }
  };

  const busy = submitting;

  return (
    <div className="space-y-4">
      <div>
        <h2 className="text-lg font-bold text-slate-900">Bulk Attendance</h2>
        <p className="text-xs text-slate-500">
          Choose a branch, mark each student Present or Absent, then save. Students you do not select stay pending.
        </p>
      </div>

      <div className="rounded-xl border border-slate-200 bg-white p-4">
        <label htmlFor="bulk-branch" className="mb-1 block text-xs font-medium text-slate-700">
          Branch
        </label>
        <div className="flex flex-wrap items-center gap-2">
          <select
            id="bulk-branch"
            value={branchId ?? ''}
            onChange={(e) => onBranchChange(e.target.value)}
            disabled={branches === null || busy}
            className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-indigo-500 disabled:opacity-60 sm:w-80"
          >
            <option value="">{branches === null ? 'Loading branches…' : 'Select a branch'}</option>
            {(branches ?? []).map((branch) => {
              const reason = branchUnavailableReason(branch);
              return (
                <option key={branch.branchId} value={branch.branchId} disabled={reason !== null}>
                  {branch.branchName} ({branch.branchCode}){reason ? ` — ${reason}` : ''}
                </option>
              );
            })}
          </select>
          {branchId !== null && (
            <button
              type="button"
              onClick={() => void loadPending(branchId)}
              disabled={pendingLoading || busy}
              className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 px-3 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-60"
            >
              <RefreshCw className={`h-3.5 w-3.5 ${pendingLoading ? 'animate-spin' : ''}`} />
              Refresh
            </button>
          )}
        </div>
        {branchesError && (
          <p role="alert" className="mt-2 rounded-lg bg-rose-50 p-2 text-xs text-rose-800">
            {branchesError}{' '}
            <button type="button" onClick={() => void loadBranches()} className="font-semibold underline">
              Retry
            </button>
          </p>
        )}
        {branches !== null && !branchesError && branches.length === 0 && (
          <p className="mt-2 text-xs text-slate-500">No branches found for your organisation.</p>
        )}
      </div>

      {banner && (
        <div
          role={banner.kind === 'error' ? 'alert' : 'status'}
          className={`flex items-start gap-2 rounded-lg p-3 text-xs ${
            banner.kind === 'success'
              ? 'bg-emerald-50 text-emerald-900'
              : banner.kind === 'error'
                ? 'bg-rose-50 text-rose-800'
                : 'bg-slate-100 text-slate-700'
          }`}
        >
          {banner.kind === 'success' ? (
            <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0" />
          ) : (
            <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" />
          )}
          <span>{banner.text}</span>
        </div>
      )}

      {pendingError && (
        <p role="alert" className="rounded-lg bg-rose-50 p-3 text-xs text-rose-800">
          {pendingError}
        </p>
      )}

      {branchId !== null && pendingLoading && !pending && (
        <div className="flex items-center gap-2 rounded-xl border border-slate-200 bg-white p-4 text-xs text-slate-500">
          <Loader2 className="h-4 w-4 animate-spin" /> Loading pending students…
        </div>
      )}

      {pending && branchId !== null && (
        <section className="overflow-hidden rounded-xl border border-slate-200 bg-white" aria-label="Pending students">
          <div className="grid grid-cols-2 gap-3 border-b border-slate-100 p-4 sm:grid-cols-4">
            <div>
              <div className="flex items-center gap-1 text-[11px] text-slate-500">
                <CalendarDays className="h-3.5 w-3.5" /> Attendance date
              </div>
              <div className="text-sm font-semibold text-slate-900" data-testid="attendance-date">
                {formatLocalDate(pending.date)}
              </div>
              <div className="text-[11px] text-slate-400">{pending.timeZone}</div>
            </div>
            <div>
              <div className="text-[11px] text-slate-500">Eligible</div>
              <div className="text-sm font-semibold text-slate-900">{pending.eligibleStudents}</div>
            </div>
            <div>
              <div className="text-[11px] text-slate-500">Already marked</div>
              <div className="text-sm font-semibold text-slate-900">{pending.markedCount}</div>
            </div>
            <div>
              <div className="text-[11px] text-slate-500">Pending</div>
              <div className="text-sm font-semibold text-amber-700" data-testid="pending-count">
                {pending.pendingCount}
              </div>
            </div>
          </div>

          {students.length === 0 ? (
            <p className="p-6 text-center text-sm text-slate-500">
              No pending students. Everyone eligible in {branchName || 'this branch'} is already marked for today.
            </p>
          ) : (
            <>
              <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 px-4 py-2.5">
                <p className="text-xs text-slate-500">
                  {students.length} pending student{students.length === 1 ? '' : 's'}. Nothing is selected until you choose.
                </p>
                <div className="flex gap-2">
                  <button
                    type="button"
                    onClick={() => setSelections((s) => markAllPresent(students, s))}
                    disabled={busy}
                    className="rounded-lg border border-emerald-300 px-2.5 py-1.5 text-xs font-semibold text-emerald-800 hover:bg-emerald-50 disabled:opacity-60"
                  >
                    Mark all Present
                  </button>
                  <button
                    type="button"
                    onClick={() => setSelections(new Map())}
                    disabled={busy || counts.total === 0}
                    className="rounded-lg border border-slate-300 px-2.5 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-60"
                  >
                    Clear
                  </button>
                </div>
              </div>

              <ul className="divide-y divide-slate-100">
                {students.map((student) => {
                  const mark = selections.get(student.studentId);
                  return (
                    <li
                      key={student.studentId}
                      className="flex flex-col gap-2 px-4 py-3 sm:flex-row sm:items-center sm:justify-between"
                    >
                      <div className="min-w-0">
                        <div className="truncate text-sm font-medium text-slate-900">{student.fullName}</div>
                        <div className="text-[11px] text-slate-500">{student.studentCode}</div>
                      </div>
                      <div role="group" aria-label={`Attendance for ${student.fullName}`} className="grid grid-cols-2 gap-2 sm:w-56">
                        <button
                          type="button"
                          aria-pressed={mark === 'present'}
                          disabled={busy}
                          onClick={() => setSelections((s) => toggleMark(s, student.studentId, 'present'))}
                          className={`flex min-h-10 items-center justify-center gap-1.5 rounded-lg border px-3 text-xs font-semibold transition disabled:opacity-60 ${
                            mark === 'present'
                              ? 'border-emerald-600 bg-emerald-600 text-white'
                              : 'border-slate-300 bg-white text-slate-700 hover:bg-emerald-50'
                          }`}
                        >
                          <Check className="h-3.5 w-3.5" /> Present
                        </button>
                        <button
                          type="button"
                          aria-pressed={mark === 'absent'}
                          disabled={busy}
                          onClick={() => setSelections((s) => toggleMark(s, student.studentId, 'absent'))}
                          className={`flex min-h-10 items-center justify-center gap-1.5 rounded-lg border px-3 text-xs font-semibold transition disabled:opacity-60 ${
                            mark === 'absent'
                              ? 'border-rose-600 bg-rose-600 text-white'
                              : 'border-slate-300 bg-white text-slate-700 hover:bg-rose-50'
                          }`}
                        >
                          <X className="h-3.5 w-3.5" /> Absent
                        </button>
                      </div>
                    </li>
                  );
                })}
              </ul>

              <div className="sticky bottom-0 border-t border-slate-200 bg-white p-3 shadow-[0_-2px_8px_rgba(15,23,42,0.06)]">
                {overLimit && (
                  <p role="alert" className="mb-2 rounded-lg bg-amber-50 p-2 text-xs text-amber-900">
                    A batch can contain at most {MAX_BATCH} students. Clear some selections and save in several batches.
                  </p>
                )}
                {confirming && confirmable ? (
                  <div className="space-y-2" role="group" aria-label="Confirm attendance">
                    <p className="text-xs text-slate-800">
                      Save <strong>{counts.present} Present</strong> and <strong>{counts.absent} Absent</strong> for{' '}
                      <strong>{formatLocalDate(pending.date)}</strong> in {branchName}? This marks {counts.total} student
                      {counts.total === 1 ? '' : 's'}; the other {students.length - counts.total} stay pending.
                    </p>
                    <div className="flex gap-2">
                      <button
                        type="button"
                        onClick={() => void submit()}
                        disabled={submitting}
                        className="inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2 text-xs font-semibold text-white disabled:opacity-60"
                      >
                        {submitting && <Loader2 className="h-3.5 w-3.5 animate-spin" />}
                        {submitting ? 'Saving…' : 'Confirm and save'}
                      </button>
                      <button
                        type="button"
                        onClick={() => setConfirming(false)}
                        disabled={submitting}
                        className="rounded-lg border border-slate-300 px-4 py-2 text-xs font-semibold text-slate-700 disabled:opacity-60"
                      >
                        Back
                      </button>
                    </div>
                  </div>
                ) : (
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div className="text-xs text-slate-700" aria-live="polite" data-testid="selection-summary">
                      <span className="font-semibold text-emerald-700">{counts.present} Present</span>
                      {' · '}
                      <span className="font-semibold text-rose-700">{counts.absent} Absent</span>
                      {' · '}
                      <span>
                        {counts.total} of {students.length} selected
                      </span>
                    </div>
                    <button
                      type="button"
                      onClick={() => setConfirming(true)}
                      disabled={!canSubmit}
                      className="w-full rounded-lg bg-indigo-600 px-4 py-2 text-xs font-semibold text-white disabled:cursor-not-allowed disabled:opacity-50 sm:w-auto"
                    >
                      Review and save
                    </button>
                  </div>
                )}
              </div>
            </>
          )}
        </section>
      )}
    </div>
  );
}

function NoAccess() {
  return (
    <div role="alert" className="flex items-start gap-2 rounded-xl border border-amber-200 bg-amber-50 p-5 text-xs text-amber-900">
      <ShieldAlert className="mt-0.5 h-4 w-4 shrink-0" />
      <div>
        <div className="text-sm font-bold">Bulk Attendance is not available to your account</div>
        <p className="mt-1">You need the attendance.mark permission. Ask an administrator if you should have it.</p>
      </div>
    </div>
  );
}

/** Bulk Attendance. Shown only with the backend-granted attendance.mark permission; the backend still authorizes every call. */
export function BulkAttendancePage() {
  return (
    <PermissionGate code="attendance.mark" fallback={<NoAccess />}>
      <BulkAttendanceScreen />
    </PermissionGate>
  );
}
