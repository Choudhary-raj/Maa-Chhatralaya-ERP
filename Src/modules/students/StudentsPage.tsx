import { useEffect, useMemo, useRef, useState } from 'react';
import { AlertTriangle, ChevronLeft, ChevronRight, Loader2, RefreshCw, Search, ShieldAlert, X } from 'lucide-react';
import { ApiError, createStudentApi, type BranchDto, type StudentListPageDto } from '../../core/api';
import { useAuth } from '../../core/auth/AuthContext';
import { PermissionGate } from '../../core/components/PermissionGate';
import {
  MAX_SEARCH_LENGTH,
  PAGE_SIZE,
  SEARCH_DEBOUNCE_MS,
  branchLabel,
  hasActiveFilters,
  normalizeSearch,
  placeName,
  rangeLabel,
  statusToIsActive,
  type StatusFilter,
} from './studentList';

type Failure = { kind: 'forbidden' | 'error'; text: string };

function StatusBadge({ active }: { active: boolean }) {
  return (
    <span
      className={`inline-flex rounded-full px-2 py-0.5 text-[11px] font-semibold ${
        active ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-600'
      }`}
    >
      {active ? 'Active' : 'Inactive'}
    </span>
  );
}

function StudentsScreen() {
  const { api, refreshPermissions } = useAuth();
  const studentApi = useMemo(() => createStudentApi(api), [api]);

  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState(''); // the debounced, applied text
  const [branchId, setBranchId] = useState<number | null>(null);
  const [status, setStatus] = useState<StatusFilter>('all');
  const [page, setPage] = useState(1);
  const [reload, setReload] = useState(0);

  const [branches, setBranches] = useState<BranchDto[] | null>(null);
  const [branchesFailed, setBranchesFailed] = useState(false);

  const [data, setData] = useState<StudentListPageDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [failure, setFailure] = useState<Failure | null>(null);

  const seq = useRef(0); // only the newest request may update the screen

  // Branches feed the filter only. If they cannot be loaded the list still works.
  useEffect(() => {
    const controller = new AbortController();
    studentApi
      .listBranches(controller.signal)
      .then(setBranches)
      .catch((e: unknown) => {
        if (controller.signal.aborted) return;
        setBranches([]);
        if (!(e instanceof ApiError && e.status === 401)) setBranchesFailed(true);
      });
    return () => controller.abort();
  }, [studentApi]);

  // Debounce typing; Enter or blur applies at once.
  useEffect(() => {
    const next = normalizeSearch(searchInput);
    if (next === search) return;
    const timer = setTimeout(() => {
      setSearch(next);
      setPage(1);
    }, SEARCH_DEBOUNCE_MS);
    return () => clearTimeout(timer);
  }, [searchInput, search]);

  useEffect(() => {
    const mine = ++seq.current;
    const controller = new AbortController();
    setLoading(true);
    setFailure(null);
    studentApi
      .list({ page, pageSize: PAGE_SIZE, search, branchId, isActive: statusToIsActive(status) }, controller.signal)
      .then((result) => {
        if (mine !== seq.current) return; // a newer request superseded this one
        if (result.totalPages > 0 && result.page > result.totalPages) {
          setPage(result.totalPages); // the list shrank under us: move to the last real page
          return;
        }
        setData(result);
        setLoading(false);
      })
      .catch((e: unknown) => {
        if (mine !== seq.current || controller.signal.aborted) return;
        setLoading(false);
        if (e instanceof ApiError && e.status === 401) {
          setData(null); // the session ended; the app returns to sign-in
          return;
        }
        setData(null);
        if (e instanceof ApiError && e.status === 403) {
          void refreshPermissions();
          setFailure({ kind: 'forbidden', text: 'Your account is not allowed to view students. Your access has been refreshed.' });
        } else {
          setFailure({ kind: 'error', text: e instanceof ApiError ? e.message : 'Something went wrong. Please try again.' });
        }
      });
    return () => controller.abort();
  }, [studentApi, page, search, branchId, status, reload, refreshPermissions]);

  const applyNow = () => {
    const next = normalizeSearch(searchInput);
    if (next !== search) {
      setSearch(next);
      setPage(1);
    }
  };

  const clearFilters = () => {
    setSearchInput('');
    setSearch('');
    setBranchId(null);
    setStatus('all');
    setPage(1);
  };

  const filtered = hasActiveFilters(search, branchId, status);
  const rows = data?.items ?? [];
  const totalPages = data?.totalPages ?? 0;
  const canPrev = !loading && page > 1;
  const canNext = !loading && data !== null && page < totalPages;
  const blocked = failure?.kind === 'forbidden';

  return (
    <div className="space-y-4">
      <div>
        <h2 className="text-lg font-bold text-slate-900">Students</h2>
        <p className="text-xs text-slate-500">
          Students of your organisation. The branch and status filters only narrow this list; they do not limit what
          you are allowed to see.
        </p>
      </div>

      {!blocked && (
        <form
          role="search"
          aria-label="Filter students"
          onSubmit={(e) => {
            e.preventDefault();
            applyNow();
          }}
          className="grid gap-3 rounded-xl border border-slate-200 bg-white p-4 sm:grid-cols-2 lg:grid-cols-[2fr_1fr_1fr_auto]"
        >
          <div>
            <label htmlFor="student-search" className="mb-1 block text-xs font-medium text-slate-700">
              Search by name or code
            </label>
            <div className="relative">
              <Search className="pointer-events-none absolute left-2.5 top-2.5 h-4 w-4 text-slate-400" />
              <input
                id="student-search"
                type="search"
                value={searchInput}
                maxLength={MAX_SEARCH_LENGTH}
                onChange={(e) => setSearchInput(e.target.value)}
                onBlur={applyNow}
                placeholder="e.g. Asha or MCH-0012"
                autoComplete="off"
                className="w-full rounded-lg border border-slate-300 bg-white py-2 pl-8 pr-3 text-sm outline-none focus:border-indigo-500"
              />
            </div>
          </div>
          <div>
            <label htmlFor="student-branch" className="mb-1 block text-xs font-medium text-slate-700">
              Branch
            </label>
            <select
              id="student-branch"
              value={branchId ?? ''}
              onChange={(e) => {
                setBranchId(e.target.value ? Number(e.target.value) : null);
                setPage(1);
              }}
              disabled={branches === null}
              className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-indigo-500 disabled:opacity-60"
            >
              <option value="">{branches === null ? 'Loading branches…' : 'All branches'}</option>
              {(branches ?? []).map((branch) => (
                <option key={branch.branchId} value={branch.branchId}>
                  {branch.branchName}
                  {branch.isActive ? '' : ' (inactive)'}
                </option>
              ))}
            </select>
          </div>
          <div>
            <label htmlFor="student-status" className="mb-1 block text-xs font-medium text-slate-700">
              Status
            </label>
            <select
              id="student-status"
              value={status}
              onChange={(e) => {
                setStatus(e.target.value as StatusFilter);
                setPage(1);
              }}
              className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-indigo-500"
            >
              <option value="all">All students</option>
              <option value="active">Active only</option>
              <option value="inactive">Inactive only</option>
            </select>
          </div>
          <div className="flex items-end gap-2">
            {filtered && (
              <button
                type="button"
                onClick={clearFilters}
                className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 px-3 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50"
              >
                <X className="h-3.5 w-3.5" />
                Clear filters
              </button>
            )}
            <button
              type="button"
              onClick={() => setReload((n) => n + 1)}
              disabled={loading}
              className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 px-3 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-60"
            >
              <RefreshCw className={`h-3.5 w-3.5 ${loading ? 'animate-spin' : ''}`} />
              Refresh
            </button>
          </div>
          {branchesFailed && (
            <p className="text-xs text-amber-800 sm:col-span-2 lg:col-span-4">
              The branch list could not be loaded, so the branch filter is unavailable. Search and status still work.
            </p>
          )}
        </form>
      )}

      {failure && (
        <div
          role="alert"
          className={`flex items-start gap-2 rounded-xl border p-4 text-xs ${
            blocked ? 'border-amber-200 bg-amber-50 text-amber-900' : 'border-rose-200 bg-rose-50 text-rose-800'
          }`}
        >
          {blocked ? <ShieldAlert className="mt-0.5 h-4 w-4 shrink-0" /> : <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" />}
          <div>
            <p>{failure.text}</p>
            {!blocked && (
              <button type="button" onClick={() => setReload((n) => n + 1)} className="mt-1 font-semibold underline">
                Try again
              </button>
            )}
          </div>
        </div>
      )}

      {!failure && (
        <section aria-label="Student list" aria-busy={loading} className="space-y-3">
          {loading && data === null && (
            <div role="status" className="flex items-center gap-2 rounded-xl border border-slate-200 bg-white p-6 text-xs text-slate-600">
              <Loader2 className="h-4 w-4 animate-spin" />
              Loading students…
            </div>
          )}

          {data !== null && data.totalCount === 0 && (
            <div className="rounded-xl border border-dashed border-slate-300 bg-white p-6 text-center text-xs text-slate-600" data-testid="students-empty">
              {filtered ? (
                <>
                  <p className="font-semibold text-slate-800">No students match these filters.</p>
                  <button type="button" onClick={clearFilters} className="mt-2 font-semibold text-indigo-700 underline">
                    Clear filters
                  </button>
                </>
              ) : (
                <p className="font-semibold text-slate-800">There are no students yet.</p>
              )}
            </div>
          )}

          {data !== null && data.totalCount > 0 && (
            <div className={loading ? 'opacity-60 transition-opacity' : 'transition-opacity'}>
              {/* Desktop: table */}
              <div className="hidden overflow-x-auto rounded-xl border border-slate-200 bg-white md:block" data-testid="students-table">
                <table className="w-full text-left text-xs">
                  <caption className="sr-only">Students</caption>
                  <thead className="bg-slate-50 text-[11px] uppercase tracking-wide text-slate-500">
                    <tr>
                      <th scope="col" className="px-3 py-2 font-semibold">Code</th>
                      <th scope="col" className="px-3 py-2 font-semibold">Name</th>
                      <th scope="col" className="px-3 py-2 font-semibold">Branch</th>
                      <th scope="col" className="px-3 py-2 font-semibold">Room</th>
                      <th scope="col" className="px-3 py-2 font-semibold">Bed</th>
                      <th scope="col" className="px-3 py-2 font-semibold">Status</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {rows.map((row) => (
                      <tr key={row.studentId}>
                        <td className="whitespace-nowrap px-3 py-2 font-mono text-slate-700">{row.studentCode}</td>
                        <td className="px-3 py-2 font-medium text-slate-900">{row.fullName}</td>
                        <td className="px-3 py-2 text-slate-700">{branchLabel(row)}</td>
                        <td className="px-3 py-2 text-slate-700">{placeName(row.roomNumber)}</td>
                        <td className="px-3 py-2 text-slate-700">{placeName(row.bedNumber)}</td>
                        <td className="px-3 py-2"><StatusBadge active={row.isActive} /></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              {/* Mobile: cards */}
              <ul className="space-y-2 md:hidden" data-testid="students-cards" aria-label="Students">
                {rows.map((row) => (
                  <li key={row.studentId} className="rounded-xl border border-slate-200 bg-white p-3">
                    <div className="flex items-start justify-between gap-2">
                      <div className="min-w-0">
                        <div className="truncate text-sm font-semibold text-slate-900">{row.fullName}</div>
                        <div className="font-mono text-[11px] text-slate-600">{row.studentCode}</div>
                      </div>
                      <StatusBadge active={row.isActive} />
                    </div>
                    <dl className="mt-2 grid grid-cols-3 gap-2 text-[11px]">
                      <div><dt className="text-slate-500">Branch</dt><dd className="font-medium text-slate-800">{branchLabel(row)}</dd></div>
                      <div><dt className="text-slate-500">Room</dt><dd className="font-medium text-slate-800">{placeName(row.roomNumber)}</dd></div>
                      <div><dt className="text-slate-500">Bed</dt><dd className="font-medium text-slate-800">{placeName(row.bedNumber)}</dd></div>
                    </dl>
                  </li>
                ))}
              </ul>
            </div>
          )}

          {data !== null && data.totalCount > 0 && (
            <nav aria-label="Pagination" className="flex flex-wrap items-center justify-between gap-2 text-xs text-slate-600">
              <span data-testid="students-range" role="status">
                {rangeLabel(data.page, data.pageSize, rows.length, data.totalCount)}
              </span>
              <div className="flex items-center gap-2">
                <button
                  type="button"
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                  disabled={!canPrev}
                  className="inline-flex items-center gap-1 rounded-lg border border-slate-300 px-3 py-1.5 font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                >
                  <ChevronLeft className="h-3.5 w-3.5" />
                  Previous
                </button>
                <span data-testid="students-page">
                  Page {data.page} of {totalPages}
                </span>
                <button
                  type="button"
                  onClick={() => setPage((p) => p + 1)}
                  disabled={!canNext}
                  className="inline-flex items-center gap-1 rounded-lg border border-slate-300 px-3 py-1.5 font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                >
                  Next
                  <ChevronRight className="h-3.5 w-3.5" />
                </button>
              </div>
            </nav>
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
        <div className="text-sm font-bold">Students is not available to your account</div>
        <p className="mt-1">You need the student.view permission. Ask an administrator if you should have it.</p>
      </div>
    </div>
  );
}

/** Students list. Shown only with the backend-granted student.view permission; the backend still authorizes every call. */
export function StudentsPage() {
  return (
    <PermissionGate code="student.view" fallback={<NoAccess />}>
      <StudentsScreen />
    </PermissionGate>
  );
}
