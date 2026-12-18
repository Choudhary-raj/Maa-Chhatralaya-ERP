import { AlertTriangle, ArrowRight, Loader2, RefreshCw } from 'lucide-react';
import { useAuth } from '../../core/auth/AuthContext';
import { visibleModules, type ErpModuleId } from '../../core/erp/modules';
import { AttendanceTodayCard } from '../attendance/AttendanceTodayCard';

/** The real ERP landing page. Everything shown comes from the signed-in session; there is no mock data. */
export function HomePage({ onOpen }: { onOpen: (id: ErpModuleId) => void }) {
  const { user, permissions, permissionsState, refreshPermissions } = useAuth();
  const modules = visibleModules(permissions);
  const granted = [...permissions].sort();
  const refreshing = permissionsState === 'refreshing';

  return (
    <div className="space-y-5">
      <div>
        <h2 className="text-lg font-bold text-slate-900">Welcome, {user?.username}</h2>
        <p className="text-xs text-slate-500">
          {user?.roleCode ? `Role: ${user.roleCode}` : 'Signed in'}
          {user ? ` · Organisation #${user.tenantId}` : ''}
        </p>
      </div>

      {permissionsState === 'error' && (
        <div role="alert" className="flex items-start gap-2 rounded-lg bg-amber-50 p-3 text-xs text-amber-900">
          <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" />
          <span>
            Your access could not be refreshed. The list below is the last one loaded, and the server still checks
            every action.{' '}
            <button type="button" onClick={() => void refreshPermissions()} className="font-semibold underline">
              Try again
            </button>
          </span>
        </div>
      )}

      <AttendanceTodayCard onOpenBulk={() => onOpen('bulk_attendance')} />

      <section aria-label="Your modules">
        <h3 className="mb-2 text-sm font-semibold text-slate-800">Your modules</h3>
        {modules.length === 0 ? (
          <p className="rounded-xl border border-dashed border-slate-300 bg-white p-5 text-xs text-slate-600">
            No modules are available to your account yet. More ERP modules are being added, and some need permissions
            you have not been granted. Ask an administrator if you expected access to something.
          </p>
        ) : (
          <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
            {modules.map((module) => (
              <div key={module.id} className="flex flex-col justify-between rounded-xl border border-slate-200 bg-white p-4">
                <div>
                  <div className="text-sm font-semibold text-slate-900">{module.label}</div>
                  <p className="mt-1 text-xs text-slate-500">{module.description}</p>
                </div>
                <button
                  type="button"
                  onClick={() => onOpen(module.id)}
                  className="mt-3 inline-flex items-center gap-1.5 self-start rounded-lg bg-indigo-600 px-3 py-1.5 text-xs font-semibold text-white"
                >
                  Open <ArrowRight className="h-3.5 w-3.5" />
                </button>
              </div>
            ))}
          </div>
        )}
      </section>

      <section aria-label="Your access" className="rounded-xl border border-slate-200 bg-white p-4">
        <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
          <h3 className="text-sm font-semibold text-slate-800">Your access</h3>
          <button
            type="button"
            onClick={() => void refreshPermissions()}
            disabled={refreshing}
            className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 px-2.5 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-60"
          >
            {refreshing ? <Loader2 className="h-3.5 w-3.5 animate-spin" /> : <RefreshCw className="h-3.5 w-3.5" />}
            {refreshing ? 'Refreshing…' : 'Refresh access'}
          </button>
        </div>
        <details>
          <summary className="cursor-pointer text-xs font-medium text-slate-600">Technical details</summary>
          {granted.length === 0 ? (
            <p className="mt-2 text-xs text-slate-500">No permissions are granted to your account.</p>
          ) : (
            <ul className="mt-2 flex flex-wrap gap-1.5">
              {granted.map((code) => (
                <li key={code} className="rounded-md bg-slate-100 px-2 py-1 font-mono text-[11px] text-slate-700">
                  {code}
                </li>
              ))}
            </ul>
          )}
        </details>
        <p className="mt-3 text-[11px] text-slate-400">
          This list only controls what is shown here. The server checks your permissions again on every action.
        </p>
      </section>
    </div>
  );
}
