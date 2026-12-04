import { Lock } from 'lucide-react';
import { AuditLogCard } from '../../core/components/AuditLogCard';
import { useAppSession } from '../../core/context/AppSessionContext';
import { canAccessFloor } from '../../core/permissions/evaluateAccess';

export function WardenDeskStub() {
  const { activeTenant, activeUser, activeBranchId, toggleSaasFeature } = useAppSession();

  const branchesToShow = activeTenant.branches.filter(
    (b) => activeBranchId === 'ALL' || b.id === activeBranchId
  );

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h2 className="text-lg font-bold text-slate-900">
            Warden / Operations Desk (Floor-Scoped Preview)
          </h2>
          <p className="text-xs text-slate-500">
            Daily ops (Biometric/RFID/QR/Manual Attendance, Gate Pass, Beds). P&L aur Bank access default blocked hai.
          </p>
        </div>

        <label className="flex cursor-pointer items-center gap-2 rounded-lg border border-slate-200 bg-white px-3 py-1.5 text-xs font-medium">
          <input
            type="checkbox"
            checked={activeTenant.saasFeatures.strictGatePass}
            onChange={() => toggleSaasFeature('strictGatePass')}
            className="h-3.5 w-3.5 rounded text-indigo-600"
          />
          <span>Strict Gate Pass ({activeTenant.saasFeatures.setupPreset})</span>
        </label>
      </div>

      <div className="grid gap-3 sm:grid-cols-3">
        <div className="rounded-xl border border-slate-200 bg-white p-3.5 text-xs">
          <div className="text-slate-500">P&L / Bank Access</div>
          <div className="mt-1 font-semibold text-rose-700">
            {activeUser.permissions['pnl.view'] ? 'Enabled (Override)' : 'Blocked (Restricted)'}
          </div>
        </div>
        <div className="rounded-xl border border-slate-200 bg-white p-3.5 text-xs">
          <div className="text-slate-500">Gate Pass Mode</div>
          <div className="mt-1 font-semibold text-slate-900">
            {activeTenant.saasFeatures.strictGatePass ? 'Strict Approval Required' : 'Simplified / Optional'}
          </div>
        </div>
        <div className="rounded-xl border border-slate-200 bg-white p-3.5 text-xs">
          <div className="text-slate-500">Fee / Cash Entry</div>
          <div className="mt-1 font-semibold text-slate-900">
            {activeUser.permissions['fees.collect_cash'] ? 'Allowed' : 'Disabled'}
          </div>
        </div>
      </div>

      <div className="rounded-xl border border-slate-200 bg-white p-4">
        <h3 className="mb-3 text-sm font-semibold text-slate-900">
          Assigned Floor Visibility (Point 01 Floor Restriction Test)
        </h3>
        <div className="space-y-3">
          {branchesToShow.map((branch) =>
            branch.buildings.map((building) => (
              <div key={building.id} className="space-y-2">
                <div className="text-xs font-semibold text-slate-600">
                  {branch.name} — {building.name}
                </div>
                <div className="grid gap-2 sm:grid-cols-3">
                  {building.floors.map((floor) => {
                    const allowed = canAccessFloor(activeUser, branch.id, building.id, floor.id);
                    return (
                      <div
                        key={floor.id}
                        className={`rounded-lg border p-3 text-xs ${
                          allowed
                            ? 'border-emerald-200 bg-emerald-50/50 text-slate-800'
                            : 'border-slate-200 bg-slate-100 text-slate-400'
                        }`}
                      >
                        <div className="flex items-center justify-between font-semibold">
                          <span>{floor.name}</span>
                          {!allowed && <Lock className="h-3.5 w-3.5 text-slate-400" />}
                        </div>
                        <div className="mt-1 text-[11px]">
                          {allowed
                            ? `${floor.roomCount} rooms • ${floor.capacity} beds accessible`
                            : 'Locked by Floor-Wise Assignment'}
                        </div>
                      </div>
                    );
                  })}
                </div>
              </div>
            ))
          )}
        </div>
      </div>

      <AuditLogCard categories={['LEAVE', 'SCOPE', 'SAAS_TOGGLE']} title="Operations Audit Log" />
    </div>
  );
}
