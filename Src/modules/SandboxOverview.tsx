import { BUSINESS_MODES } from '../config/modeMatrix';
import { PERMISSION_CATALOG } from '../config/permissionCatalog';
import { ROLE_DISPLAY_NAMES } from '../config/defaultRoles';
import { AuditLogCard } from '../core/components/AuditLogCard';
import { useAppSession } from '../core/context/AppSessionContext';
import { canAccessFloor, evaluateSuperAdminTenantAccess } from '../core/permissions/evaluateAccess';
import type { SetupPreset } from '../types/tenant';

export function SandboxOverview() {
  const {
    activeTenant,
    activeUser,
    setActiveModule,
    applySetupPreset,
    toggleSaasFeature,
  } = useAppSession();
  const modeMeta = BUSINESS_MODES.find((m) => m.id === activeTenant.businessMode);
  const saAccess = evaluateSuperAdminTenantAccess(activeTenant);
  const { saasFeatures } = activeTenant;
  const isSuperAdmin = activeUser.baseRole === 'SUPER_ADMIN';

  const enabledPermissions = PERMISSION_CATALOG.filter((p) => activeUser.permissions[p.key]);

  return (
    <div className="space-y-5">
      <div className="rounded-xl border border-indigo-200 bg-indigo-50/70 p-4">
        <h2 className="text-base font-bold text-indigo-950">
          Access Control, Business Mode & SaaS Setup Sandbox
        </h2>
        <p className="mt-1 text-xs text-indigo-900">
          Top bar se <strong>Business Mode</strong>, <strong>Branch</strong>, ya{' '}
          <strong>Role</strong> switch karein aur neeche Hostel / PG / College toggles test karein.
        </p>
      </div>

      {/* SaaS Setup Flexibility Toggles */}
      <div className="rounded-xl border border-slate-200 bg-white p-4">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <h3 className="text-sm font-semibold text-slate-900">
              Hostel / PG / College Setup Toggles (Point 04 SaaS Flexibility)
            </h3>
            <p className="text-xs text-slate-500">
              Strict gate-pass, immediate leave alert aur lunch/container delivery ko setup ke hisaab se ON/OFF karein.
            </p>
          </div>
          <div className="flex items-center gap-1.5">
            {(['HOSTEL', 'PG', 'COLLEGE'] as SetupPreset[]).map((preset) => (
              <button
                key={preset}
                type="button"
                onClick={() => applySetupPreset(preset)}
                className={`rounded-lg px-2.5 py-1 text-xs font-semibold ${
                  saasFeatures.setupPreset === preset
                    ? 'bg-indigo-600 text-white'
                    : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
                }`}
              >
                {preset} Preset
              </button>
            ))}
          </div>
        </div>

        <div className="mt-3 grid gap-3 sm:grid-cols-3">
          <label className="flex cursor-pointer items-center justify-between rounded-lg border border-slate-200 bg-slate-50 px-3 py-2 text-xs">
            <span className="font-medium text-slate-800">Strict Gate Pass</span>
            <input
              type="checkbox"
              checked={saasFeatures.strictGatePass}
              onChange={() => toggleSaasFeature('strictGatePass')}
              className="h-4 w-4 rounded text-indigo-600"
            />
          </label>
          <label className="flex cursor-pointer items-center justify-between rounded-lg border border-slate-200 bg-slate-50 px-3 py-2 text-xs">
            <span className="font-medium text-slate-800">Immediate Leave Parent Alert</span>
            <input
              type="checkbox"
              checked={saasFeatures.immediateLeaveAlert}
              onChange={() => toggleSaasFeature('immediateLeaveAlert')}
              className="h-4 w-4 rounded text-indigo-600"
            />
          </label>
          <label className="flex cursor-pointer items-center justify-between rounded-lg border border-slate-200 bg-slate-50 px-3 py-2 text-xs">
            <span className="font-medium text-slate-800">Lunch / Container Delivery</span>
            <input
              type="checkbox"
              checked={saasFeatures.lunchContainerDelivery}
              onChange={() => toggleSaasFeature('lunchContainerDelivery')}
              className="h-4 w-4 rounded text-indigo-600"
            />
          </label>
        </div>
      </div>

      <div className="grid gap-4 md:grid-cols-3">
        <div className="rounded-xl border border-slate-200 bg-white p-4">
          <div className="text-[11px] font-semibold text-slate-400 uppercase">Business Mode</div>
          <div className="mt-1 text-sm font-bold text-slate-900">{modeMeta?.label}</div>
          <p className="mt-1 text-xs text-slate-500">{modeMeta?.description}</p>
        </div>

        <div className="rounded-xl border border-slate-200 bg-white p-4">
          <div className="text-[11px] font-semibold text-slate-400 uppercase">Active Persona</div>
          <div className="mt-1 text-sm font-bold text-slate-900">{activeUser.name}</div>
          <p className="mt-1 text-xs text-slate-500">
            {activeUser.customRoleName ?? ROLE_DISPLAY_NAMES[activeUser.baseRole]} •{' '}
            {enabledPermissions.length} permissions active
          </p>
        </div>

        <div className="rounded-xl border border-slate-200 bg-white p-4">
          <div className="text-[11px] font-semibold text-slate-400 uppercase">
            SaaS Plan & Privacy
          </div>
          <div className="mt-1 text-sm font-bold text-slate-900">
            {activeTenant.plan} (till {activeTenant.validityEnd})
          </div>
          <p className="mt-1 text-xs text-slate-500">
            Super Admin Privacy: <strong>{activeTenant.privacyMode}</strong>
            {activeTenant.privacyMode === 'APPROVAL' &&
              (saAccess.canInspect ? ' (Approved)' : ' (Awaiting Owner OK)')}
          </p>
        </div>
      </div>

      <div className="grid gap-4 md:grid-cols-2">
        <div className="rounded-xl border border-slate-200 bg-white p-4">
          <div className="flex items-center justify-between">
            <h3 className="text-sm font-semibold text-slate-900">Active Permission Checkboxes</h3>
            <button
              type="button"
              onClick={() => setActiveModule('staff_roles')}
              className="text-xs font-semibold text-indigo-600 hover:underline"
            >
              Edit in Role Manager →
            </button>
          </div>
          <div className="mt-3 flex flex-wrap gap-1.5">
            {enabledPermissions.map((p) => (
              <span
                key={p.key}
                className="rounded-md bg-emerald-50 px-2 py-1 text-[11px] font-medium text-emerald-800 ring-1 ring-emerald-200"
              >
                {p.label}
              </span>
            ))}
          </div>
        </div>

        <div className="rounded-xl border border-slate-200 bg-white p-4">
          <h3 className="text-sm font-semibold text-slate-900">Floor-Wise Scope Status</h3>
          <div className="mt-3 flex flex-wrap gap-1.5">
            {activeTenant.businessMode === 'ONLY_MESS' ? (
              <span className="text-xs text-slate-500">
                Rooms & Floors hidden in ONLY_MESS mode.
              </span>
            ) : (
              activeTenant.branches.flatMap((b) =>
                b.buildings.flatMap((bld) =>
                  bld.floors.map((fl) => {
                    const allowed = canAccessFloor(activeUser, b.id, bld.id, fl.id);
                    return (
                      <span
                        key={fl.id}
                        className={`rounded-md px-2 py-1 text-[11px] font-medium ${
                          allowed
                            ? 'bg-indigo-50 text-indigo-800 ring-1 ring-indigo-200'
                            : 'bg-slate-100 text-slate-400 line-through'
                        }`}
                      >
                        {fl.name}
                      </span>
                    );
                  })
                )
              )
            )}
          </div>
        </div>
      </div>

      <AuditLogCard
        forcedScope={isSuperAdmin ? 'PLATFORM_SUPER_ADMIN' : 'TENANT'}
        title={
          isSuperAdmin
            ? 'Platform Super Admin Audit Log (Isolated)'
            : 'Tenant Governance & Operations Audit Log'
        }
      />
    </div>
  );
}
