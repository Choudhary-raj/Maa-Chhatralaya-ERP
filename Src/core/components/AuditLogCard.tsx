import { useState } from 'react';
import { useAppSession } from '../context/AppSessionContext';
import type { AuditCategory, AuditScope } from '../../types/operations';

interface AuditLogCardProps {
  categories?: AuditCategory[];
  title?: string;
  /** 'PLATFORM_SUPER_ADMIN' shows only isolated Super Admin logs; 'TENANT' shows only tenant logs. */
  forcedScope?: AuditScope;
}

const CATEGORY_BADGE_STYLES: Record<AuditCategory, string> = {
  PERMISSION: 'bg-indigo-100 text-indigo-800',
  SCOPE: 'bg-purple-100 text-purple-800',
  PRIVACY: 'bg-rose-100 text-rose-800',
  MEAL: 'bg-emerald-100 text-emerald-800',
  LEAVE: 'bg-amber-100 text-amber-800',
  DELIVERY: 'bg-sky-100 text-sky-800',
  SAAS_TOGGLE: 'bg-slate-200 text-slate-800',
  PENALTY_RULE: 'bg-orange-100 text-orange-800',
  SUPPORT_ACCESS: 'bg-fuchsia-100 text-fuchsia-800',
  STAFF_GOVERNANCE: 'bg-teal-100 text-teal-800',
  DISCIPLINE_REPAIR: 'bg-yellow-100 text-yellow-800',
  EXPORT: 'bg-cyan-100 text-cyan-800',
};

/**
 * Displays isolated Audit Log entries.
 * Enforces strict separation: Super Admin platform logs are NEVER visible to Hostel Owners/Staff.
 */
export function AuditLogCard({
  categories,
  title = 'Audit Log & Override Trail',
  forcedScope,
}: AuditLogCardProps) {
  const { activeTenant, activeUser, auditLogs, overrideReason, setOverrideReason } =
    useAppSession();
  const [showAll, setShowAll] = useState(false);

  const isSuperAdmin = activeUser.baseRole === 'SUPER_ADMIN';
  const targetScope: AuditScope =
    forcedScope === 'PLATFORM_SUPER_ADMIN' && isSuperAdmin ? 'PLATFORM_SUPER_ADMIN' : 'TENANT';

  const scopedLogs = auditLogs.filter((entry) => {
    if (entry.scope !== targetScope) return false;
    if (targetScope === 'TENANT' && entry.tenantId && entry.tenantId !== activeTenant.id) {
      return false;
    }
    return true;
  });

  const visibleLogs =
    showAll || !categories || categories.length === 0
      ? scopedLogs
      : scopedLogs.filter((entry) => categories.includes(entry.category));

  return (
    <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-2xs">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <div className="flex items-center gap-2">
            <h3 className="text-sm font-semibold text-slate-900">{title}</h3>
            <span
              className={`rounded-full px-2 py-0.5 text-[10px] font-bold ${
                targetScope === 'PLATFORM_SUPER_ADMIN'
                  ? 'bg-fuchsia-100 text-fuchsia-800'
                  : 'bg-slate-100 text-slate-600'
              }`}
            >
              {targetScope === 'PLATFORM_SUPER_ADMIN'
                ? 'Platform Isolated (Hidden from Tenants)'
                : 'Tenant Audit Trail'}
            </span>
          </div>
          <p className="text-[11px] text-slate-500">
            {targetScope === 'PLATFORM_SUPER_ADMIN'
              ? 'Sirf Super Admin login, support data access aur SaaS plan/privacy logs yahan dikhte hain.'
              : 'Hostel Owner / Staff ke rule, penalty, permission, meal aur leave badlav — Super Admin logs yahan hidden hain.'}
          </p>
        </div>
        {categories && categories.length > 0 && (
          <button
            type="button"
            onClick={() => setShowAll((prev) => !prev)}
            className="rounded-lg bg-slate-100 px-2.5 py-1 text-[11px] font-semibold text-slate-700 hover:bg-slate-200"
          >
            {showAll ? 'Show Context Only' : `Show All (${scopedLogs.length})`}
          </button>
        )}
      </div>

      <div className="mt-3">
        <input
          type="text"
          value={overrideReason}
          onChange={(e) => setOverrideReason(e.target.value)}
          placeholder="Optional Override / Access Reason (agli action ke saath save hoga)..."
          className="w-full rounded-lg border border-slate-200 bg-slate-50 px-3 py-1.5 text-xs outline-none focus:border-indigo-500 focus:bg-white"
        />
      </div>

      <div className="mt-3 max-h-60 space-y-2 overflow-y-auto">
        {visibleLogs.length === 0 ? (
          <div className="rounded-lg bg-slate-50 p-3 text-xs text-slate-400">
            Is section ke liye abhi koi audit entry nahi hai.
          </div>
        ) : (
          visibleLogs.slice(0, 15).map((log) => (
            <div
              key={log.id}
              className="rounded-lg border border-slate-100 bg-slate-50 px-3 py-2 text-xs"
            >
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div className="flex items-center gap-1.5">
                  <span
                    className={`rounded px-1.5 py-0.5 text-[10px] font-bold ${
                      CATEGORY_BADGE_STYLES[log.category]
                    }`}
                  >
                    {log.category}
                  </span>
                  <span className="font-semibold text-slate-900">{log.actorName}</span>
                  <span className="text-[11px] text-slate-500">({log.actorRole})</span>
                </div>
                <span className="text-[11px] font-medium text-slate-400">{log.timestamp}</span>
              </div>
              <div className="mt-1 text-slate-800">{log.summary}</div>
              {log.reason && (
                <div className="mt-0.5 text-[11px] text-indigo-700">
                  Reason / Note: {log.reason}
                </div>
              )}
            </div>
          ))
        )}
      </div>
    </div>
  );
}
