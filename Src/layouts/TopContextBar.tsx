import { Building2, Eye, Layers, ShieldAlert, UserCheck } from 'lucide-react';
import { BUSINESS_MODES } from '../config/modeMatrix';
import { ROLE_DISPLAY_NAMES } from '../config/defaultRoles';
import { useAppSession } from '../core/context/AppSessionContext';
import type { BusinessMode } from '../types/businessMode';
import type { PrivacyMode } from '../types/tenant';

export function TopContextBar() {
  const {
    activeTenant,
    setBusinessMode,
    activeBranchId,
    setActiveBranchId,
    staffList,
    activeUser,
    setActiveUserId,
    setTenantPrivacyMode,
    toggleOwnerApproval,
  } = useAppSession();

  const canSwitchBranches =
    activeUser.baseRole === 'OWNER_ADMIN' ||
    activeUser.baseRole === 'SUPER_ADMIN' ||
    activeUser.scope.branchIds === 'ALL';

  const isSuperAdmin = activeUser.baseRole === 'SUPER_ADMIN';

  return (
    <header className="border-b border-slate-200 bg-white px-4 py-3 shadow-xs">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-3">
          <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-indigo-600 text-sm font-bold text-white">
            MC
          </div>
          <div>
            <div className="flex items-center gap-2">
              <h1 className="text-sm font-semibold text-slate-900">{activeTenant.name}</h1>
              <span className="rounded-full bg-indigo-50 px-2 py-0.5 text-[11px] font-medium text-indigo-700">
                {activeTenant.plan}
              </span>
            </div>
            <p className="text-xs text-slate-500">
              Point 01 Sandbox — Access Control, Business Modes & Custom Roles
            </p>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          {/* Business Mode Switcher */}
          <div className="flex items-center gap-1 rounded-lg border border-slate-200 bg-slate-50 p-1">
            <Layers className="ml-1.5 h-3.5 w-3.5 text-slate-500" />
            {BUSINESS_MODES.map((m) => {
              const active = activeTenant.businessMode === m.id;
              return (
                <button
                  key={m.id}
                  type="button"
                  onClick={() => setBusinessMode(m.id as BusinessMode)}
                  className={`rounded-md px-2.5 py-1 text-xs font-medium transition ${
                    active
                      ? 'bg-indigo-600 text-white shadow-xs'
                      : 'text-slate-600 hover:bg-white hover:text-slate-900'
                  }`}
                >
                  {m.label}
                </button>
              );
            })}
          </div>

          {/* Multi-Branch Switcher */}
          <div className="flex items-center gap-1.5 rounded-lg border border-slate-200 bg-white px-2.5 py-1.5">
            <Building2 className="h-3.5 w-3.5 text-slate-500" />
            <select
              aria-label="Active Branch"
              disabled={!canSwitchBranches}
              value={canSwitchBranches ? activeBranchId : activeUser.scope.branchIds[0] ?? 'ALL'}
              onChange={(e) => setActiveBranchId(e.target.value)}
              className="bg-transparent text-xs font-medium text-slate-700 outline-none disabled:cursor-not-allowed disabled:text-slate-400"
            >
              {canSwitchBranches && <option value="ALL">Combined (All Branches)</option>}
              {activeTenant.branches.map((branch) => (
                <option key={branch.id} value={branch.id}>
                  {branch.name}
                </option>
              ))}
            </select>
          </div>

          {/* Simulated Role / User Switcher */}
          <div className="flex items-center gap-1.5 rounded-lg border border-amber-200 bg-amber-50 px-2.5 py-1.5">
            <UserCheck className="h-3.5 w-3.5 text-amber-700" />
            <span className="text-[11px] font-medium text-amber-800">Simulate:</span>
            <select
              aria-label="Simulate Role"
              value={activeUser.id}
              onChange={(e) => setActiveUserId(e.target.value)}
              className="bg-transparent text-xs font-semibold text-amber-950 outline-none"
            >
              {staffList.map((member) => (
                <option key={member.id} value={member.id}>
                  {member.name} — {member.customRoleName ?? ROLE_DISPLAY_NAMES[member.baseRole]}
                </option>
              ))}
            </select>
          </div>

          {/* Super Admin Privacy Quick Control */}
          {isSuperAdmin && (
            <div className="flex items-center gap-1.5 rounded-lg border border-rose-200 bg-rose-50 px-2.5 py-1">
              <Eye className="h-3.5 w-3.5 text-rose-700" />
              <span className="text-[11px] font-medium text-rose-800">Privacy:</span>
              {(['FULL', 'MASKED', 'APPROVAL'] as PrivacyMode[]).map((pm) => (
                <button
                  key={pm}
                  type="button"
                  onClick={() => setTenantPrivacyMode(activeTenant.id, pm)}
                  className={`rounded px-2 py-0.5 text-[11px] font-semibold ${
                    activeTenant.privacyMode === pm
                      ? 'bg-rose-600 text-white'
                      : 'text-rose-700 hover:bg-rose-100'
                  }`}
                >
                  {pm}
                </button>
              ))}
              {activeTenant.privacyMode === 'APPROVAL' && (
                <button
                  type="button"
                  onClick={() => toggleOwnerApproval(activeTenant.id)}
                  className="ml-1 flex items-center gap-1 rounded bg-white px-2 py-0.5 text-[11px] font-medium text-rose-700 ring-1 ring-rose-300"
                >
                  <ShieldAlert className="h-3 w-3" />
                  {activeTenant.ownerApprovalGranted ? 'Revoke Owner OK' : 'Grant Owner OK'}
                </button>
              )}
            </div>
          )}
        </div>
      </div>
    </header>
  );
}
