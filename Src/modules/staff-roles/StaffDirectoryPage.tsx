import { useState } from 'react';
import { Plus, ShieldCheck, UserCog } from 'lucide-react';
import { DEFAULT_ROLE_PERMISSIONS, ROLE_DISPLAY_NAMES } from '../../config/defaultRoles';
import { AuditLogCard } from '../../core/components/AuditLogCard';
import { useAppSession } from '../../core/context/AppSessionContext';
import { canAccessFloor } from '../../core/permissions/evaluateAccess';
import type { BaseRoleId, StaffMember } from '../../types/roles';
import { CustomRoleBuilder } from './CustomRoleBuilder';
import { FloorScopePicker } from './FloorScopePicker';

export function StaffDirectoryPage() {
  const {
    activeTenant,
    staffList,
    activeUser,
    setActiveUserId,
    addCustomStaffMember,
  } = useAppSession();

  const [selectedId, setSelectedId] = useState<string>('usr-asst-warden');
  const [newName, setNewName] = useState('');
  const [newRoleTitle, setNewRoleTitle] = useState('');
  const [newBaseRole, setNewBaseRole] = useState<BaseRoleId>('WARDEN_MANAGER');

  const selectedStaff = staffList.find((s) => s.id === selectedId) ?? staffList[0];

  const handleCreateCustomStaff = () => {
    if (!newName.trim()) return;
    const created: StaffMember = {
      id: `usr-${Date.now()}`,
      name: newName.trim(),
      title: newRoleTitle.trim() || ROLE_DISPLAY_NAMES[newBaseRole],
      baseRole: newBaseRole,
      customRoleName: newRoleTitle.trim() || undefined,
      phone: '9822000000',
      status: 'ACTIVE',
      payroll: { monthlySalary: 0, attendanceDays: 30, advanceTaken: 0, deduction: 0 },
      permissions: { ...DEFAULT_ROLE_PERMISSIONS[newBaseRole] },
      scope: { branchIds: ['branch-main'], floorAssignments: [], routeIds: [] },
    };
    addCustomStaffMember(created);
    setSelectedId(created.id);
    setNewName('');
    setNewRoleTitle('');
  };

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-lg font-bold text-slate-900">
            Dynamic Staff & Custom Role Manager
          </h2>
          <p className="text-xs text-slate-500">
            Kisi bhi staff ke checkboxes aur floor restrictions badlein, aur turant &quot;Preview as this Staff&quot; test karein.
          </p>
        </div>

        <button
          type="button"
          onClick={() => setActiveUserId(selectedStaff.id)}
          className={`inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-semibold shadow-xs transition ${
            activeUser.id === selectedStaff.id
              ? 'bg-emerald-600 text-white'
              : 'bg-indigo-600 text-white hover:bg-indigo-700'
          }`}
        >
          <ShieldCheck className="h-4 w-4" />
          {activeUser.id === selectedStaff.id
            ? `Currently Simulating: ${selectedStaff.name}`
            : `Preview as ${selectedStaff.name}`}
        </button>
      </div>

      <div className="grid gap-5 lg:grid-cols-12">
        <div className="space-y-4 lg:col-span-4">
          <div className="rounded-xl border border-slate-200 bg-white p-3.5 shadow-2xs">
            <h3 className="mb-2.5 flex items-center gap-1.5 text-xs font-semibold tracking-wide text-slate-600 uppercase">
              <UserCog className="h-3.5 w-3.5" />
              Staff & Role Templates
            </h3>
            <div className="space-y-1.5">
              {staffList.map((member) => {
                const isSelected = member.id === selectedStaff.id;
                const isSimulating = member.id === activeUser.id;
                return (
                  <button
                    key={member.id}
                    type="button"
                    onClick={() => setSelectedId(member.id)}
                    className={`w-full rounded-lg border p-2.5 text-left transition ${
                      isSelected
                        ? 'border-indigo-500 bg-indigo-50'
                        : 'border-slate-100 hover:bg-slate-50'
                    }`}
                  >
                    <div className="flex items-center justify-between gap-2">
                      <span className="text-xs font-semibold text-slate-900">{member.name}</span>
                      {isSimulating && (
                        <span className="rounded bg-amber-100 px-1.5 py-0.5 text-[10px] font-semibold text-amber-800">
                          Active
                        </span>
                      )}
                    </div>
                    <div className="text-[11px] text-slate-500">{member.title}</div>
                  </button>
                );
              })}
            </div>
          </div>

          <div className="rounded-xl border border-slate-200 bg-white p-3.5 shadow-2xs">
            <h3 className="mb-2 text-xs font-semibold tracking-wide text-slate-600 uppercase">
              Add Custom Staff / Role
            </h3>
            <div className="space-y-2">
              <input
                type="text"
                placeholder="Staff Name (e.g. Fee Clerk)"
                value={newName}
                onChange={(e) => setNewName(e.target.value)}
                className="w-full rounded-lg border border-slate-200 px-2.5 py-1.5 text-xs outline-none focus:border-indigo-500"
              />
              <input
                type="text"
                placeholder="Custom Role Title (optional)"
                value={newRoleTitle}
                onChange={(e) => setNewRoleTitle(e.target.value)}
                className="w-full rounded-lg border border-slate-200 px-2.5 py-1.5 text-xs outline-none focus:border-indigo-500"
              />
              <select
                value={newBaseRole}
                onChange={(e) => setNewBaseRole(e.target.value as BaseRoleId)}
                className="w-full rounded-lg border border-slate-200 px-2.5 py-1.5 text-xs outline-none focus:border-indigo-500"
              >
                <option value="WARDEN_MANAGER">Base: Warden / Manager</option>
                <option value="MESS_INCHARGE">Base: Mess Incharge</option>
                <option value="DELIVERY_STAFF">Base: Delivery Runner</option>
                <option value="OWNER_ADMIN">Base: Owner / Admin</option>
              </select>
              <button
                type="button"
                onClick={handleCreateCustomStaff}
                className="flex w-full items-center justify-center gap-1 rounded-lg bg-slate-900 px-3 py-1.5 text-xs font-medium text-white hover:bg-slate-800"
              >
                <Plus className="h-3.5 w-3.5" />
                Create Staff Role
              </button>
            </div>
          </div>
        </div>

        <div className="space-y-4 lg:col-span-8">
          <FloorScopePicker selectedStaff={selectedStaff} />
          <CustomRoleBuilder selectedStaff={selectedStaff} />

          <div className="rounded-xl border border-slate-200 bg-slate-900 p-4 text-slate-100">
            <h4 className="text-xs font-semibold tracking-wide text-indigo-300 uppercase">
              Live Effective Scope Preview — {selectedStaff.name}
            </h4>
            <div className="mt-2 grid gap-3 sm:grid-cols-3">
              <div className="rounded-lg bg-slate-800 p-2.5 text-xs">
                <div className="text-slate-400">Finance / P&L / Delete</div>
                <div className="mt-1 font-semibold">
                  P&L: {selectedStaff.permissions['pnl.view'] ? 'Allowed' : 'Blocked'} • Cash:{' '}
                  {selectedStaff.permissions['fees.collect_cash'] ? 'Allowed' : 'Blocked'} • Delete:{' '}
                  {selectedStaff.permissions['records.delete'] ? 'Allowed' : 'Blocked'}
                </div>
              </div>
              <div className="rounded-lg bg-slate-800 p-2.5 text-xs sm:col-span-2">
                <div className="text-slate-400">Visible Floors ({activeTenant.name})</div>
                <div className="mt-1 flex flex-wrap gap-1.5">
                  {activeTenant.branches.flatMap((b) =>
                    b.buildings.flatMap((bld) =>
                      bld.floors.map((fl) => {
                        const ok = canAccessFloor(selectedStaff, b.id, bld.id, fl.id);
                        return (
                          <span
                            key={fl.id}
                            className={`rounded px-2 py-0.5 text-[11px] font-medium ${
                              ok
                                ? 'bg-emerald-500/20 text-emerald-300'
                                : 'bg-rose-500/20 text-rose-300 line-through'
                            }`}
                          >
                            {fl.name}
                          </span>
                        );
                      })
                    )
                  )}
                </div>
              </div>
            </div>
          </div>

          <AuditLogCard
            categories={['PERMISSION', 'SCOPE']}
            title="Permission & Scope Audit Log"
          />
        </div>
      </div>
    </div>
  );
}
