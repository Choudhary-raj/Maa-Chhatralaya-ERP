import { useState } from 'react';
import { Eye, Lock, ShieldAlert, Unlock } from 'lucide-react';
import { useAppSession } from '../../core/context/AppSessionContext';
import { evaluateSuperAdminTenantAccess } from '../../core/permissions/evaluateAccess';
import { maskCurrency, maskName, maskPhone } from '../../core/permissions/maskSensitiveData';
import type { PrivacyMode, TenantInfo } from '../../types/tenant';

interface PrivacyControlPanelProps {
  tenant: TenantInfo;
}

export function PrivacyControlPanel({ tenant }: PrivacyControlPanelProps) {
  const { setTenantPrivacyMode, toggleOwnerApproval, inspectTenantDataAsSuperAdmin } =
    useAppSession();
  const [accessReason, setAccessReason] = useState('');
  const [supportUnlockedTenantId, setSupportUnlockedTenantId] = useState<string | null>(null);

  const verdict = evaluateSuperAdminTenantAccess(tenant);
  const supportOverrideActive = supportUnlockedTenantId === tenant.id;
  const canViewData = verdict.canInspect || supportOverrideActive;

  const totalCapacity = tenant.branches.reduce(
    (sum, b) =>
      sum + b.buildings.reduce((bs, bld) => bs + bld.floors.reduce((fs, fl) => fs + fl.capacity, 0), 0),
    0
  );

  return (
    <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-2xs">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h3 className="text-sm font-semibold text-slate-900">
            Super Admin Data Access & Privacy — {tenant.name}
          </h3>
          <p className="text-xs text-slate-500">
            Super Admin kisi bhi tenant ka data inspect kar sakta hai (Full / Masked / Approval + logged reason).
          </p>
        </div>

        <div className="flex items-center gap-1.5">
          {(['FULL', 'MASKED', 'APPROVAL'] as PrivacyMode[]).map((mode) => (
            <button
              key={mode}
              type="button"
              onClick={() => setTenantPrivacyMode(tenant.id, mode)}
              className={`rounded-lg px-3 py-1.5 text-xs font-semibold ${
                tenant.privacyMode === mode
                  ? 'bg-indigo-600 text-white'
                  : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
              }`}
            >
              {mode}
            </button>
          ))}
        </div>
      </div>

      {/* Logged Support Access Bar */}
      <div className="mt-3 flex flex-wrap items-center gap-2">
        <input
          type="text"
          value={accessReason}
          onChange={(e) => setAccessReason(e.target.value)}
          placeholder="Support / Inspection Reason (e.g. Ticket #402 billing audit)..."
          className="min-w-60 flex-1 rounded-lg border border-slate-200 bg-slate-50 px-3 py-1.5 text-xs outline-none focus:border-indigo-500 focus:bg-white"
        />
        <button
          type="button"
          onClick={() => {
            setSupportUnlockedTenantId(tenant.id);
            inspectTenantDataAsSuperAdmin(
              tenant.id,
              accessReason.trim() || 'Super Admin direct tenant inspection'
            );
            setAccessReason('');
          }}
          className="inline-flex items-center gap-1.5 rounded-lg bg-slate-900 px-3 py-1.5 text-xs font-semibold text-white hover:bg-slate-800"
        >
          <Unlock className="h-3.5 w-3.5" />
          Log & Inspect Tenant Data
        </button>
      </div>

      <div className="mt-3 rounded-lg border border-slate-200 bg-slate-50 p-3.5">
        {!canViewData && verdict.requiresApproval ? (
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-2 text-xs text-rose-700">
              <Lock className="h-4 w-4 shrink-0" />
              <span>
                <strong>Approval Mode Active:</strong> Owner OK ya upar &quot;Log &amp; Inspect Tenant Data&quot; se logged support access kholein.
              </span>
            </div>
            <button
              type="button"
              onClick={() => toggleOwnerApproval(tenant.id)}
              className="inline-flex items-center gap-1 rounded-lg bg-rose-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-rose-700"
            >
              <ShieldAlert className="h-3.5 w-3.5" />
              Simulate Owner Approval
            </button>
          </div>
        ) : (
          <div className="space-y-2.5">
            <div className="flex flex-wrap items-center justify-between gap-2 text-xs">
              <span className="flex items-center gap-1.5 font-semibold text-slate-700">
                <Eye className="h-3.5 w-3.5 text-indigo-600" />
                Live Tenant Data Snapshot ({tenant.privacyMode}
                {supportOverrideActive && !verdict.canInspect ? ' • Support Override Logged' : ''})
              </span>
              {tenant.privacyMode === 'APPROVAL' && verdict.canInspect && (
                <button
                  type="button"
                  onClick={() => toggleOwnerApproval(tenant.id)}
                  className="text-[11px] font-medium text-rose-600 underline"
                >
                  Revoke Owner Approval
                </button>
              )}
            </div>
            <div className="grid gap-2 text-xs sm:grid-cols-4">
              <div className="rounded bg-white p-2.5 ring-1 ring-slate-200">
                <div className="text-slate-400">Branches / Beds</div>
                <div className="font-semibold text-slate-900">
                  {tenant.branches.length} branch • {totalCapacity} beds
                </div>
              </div>
              <div className="rounded bg-white p-2.5 ring-1 ring-slate-200">
                <div className="text-slate-400">Sample Student</div>
                <div className="font-semibold text-slate-900">
                  {maskName('Rohan Deshmukh', verdict.masked)}
                </div>
              </div>
              <div className="rounded bg-white p-2.5 ring-1 ring-slate-200">
                <div className="text-slate-400">Parent Phone</div>
                <div className="font-semibold text-slate-900">
                  {maskPhone('9823456789', verdict.masked)}
                </div>
              </div>
              <div className="rounded bg-white p-2.5 ring-1 ring-slate-200">
                <div className="text-slate-400">Monthly Collection</div>
                <div className="font-semibold text-slate-900">
                  {maskCurrency(485000, verdict.masked)}
                </div>
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
