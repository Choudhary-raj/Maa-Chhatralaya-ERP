import { AlertTriangle } from 'lucide-react';
import { PERMISSION_CATALOG } from '../../config/permissionCatalog';
import { useAppSession } from '../../core/context/AppSessionContext';
import type { PermissionDefinition, StaffMember } from '../../types/roles';

interface CustomRoleBuilderProps {
  selectedStaff: StaffMember;
}

const GROUPS: PermissionDefinition['group'][] = [
  'Operations',
  'Fees & Finance',
  'Mess & Delivery',
  'Admin & SaaS',
];

export function CustomRoleBuilder({ selectedStaff }: CustomRoleBuilderProps) {
  const { activeTenant, toggleStaffPermission } = useAppSession();

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <div>
          <h3 className="text-sm font-semibold text-slate-900">
            Checkbox Permission Matrix
          </h3>
          <p className="text-xs text-slate-500">
            Active Business Mode:{' '}
            <span className="font-semibold text-indigo-700">{activeTenant.businessMode}</span>{' '}
            — mode ke bahar ke permissions auto-disabled hain.
          </p>
        </div>
      </div>

      <div className="grid gap-4 md:grid-cols-2">
        {GROUPS.map((group) => {
          const items = PERMISSION_CATALOG.filter((p) => p.group === group);
          return (
            <div
              key={group}
              className="rounded-xl border border-slate-200 bg-white p-3.5 shadow-2xs"
            >
              <h4 className="mb-2.5 text-xs font-semibold tracking-wide text-slate-600 uppercase">
                {group}
              </h4>
              <div className="space-y-2">
                {items.map((perm) => {
                  const modeBlocked =
                    perm.relevantModes !== undefined &&
                    !perm.relevantModes.includes(activeTenant.businessMode);
                  const checked = selectedStaff.permissions[perm.key];

                  return (
                    <label
                      key={perm.key}
                      className={`flex cursor-pointer items-start gap-2.5 rounded-lg border p-2 transition ${
                        modeBlocked
                          ? 'cursor-not-allowed border-slate-100 bg-slate-50 opacity-50'
                          : checked
                            ? 'border-indigo-200 bg-indigo-50/50'
                            : 'border-slate-100 hover:bg-slate-50'
                      }`}
                    >
                      <input
                        type="checkbox"
                        checked={checked}
                        disabled={modeBlocked}
                        onChange={() => toggleStaffPermission(selectedStaff.id, perm.key)}
                        className="mt-0.5 h-4 w-4 rounded border-slate-300 text-indigo-600 focus:ring-indigo-500"
                      />
                      <div className="flex-1">
                        <div className="flex items-center gap-1.5 text-xs font-medium text-slate-900">
                          <span>{perm.label}</span>
                          {perm.sensitive && (
                            <span className="inline-flex items-center gap-0.5 rounded bg-amber-100 px-1.5 py-0.5 text-[10px] font-semibold text-amber-800">
                              <AlertTriangle className="h-2.5 w-2.5" />
                              Sensitive
                            </span>
                          )}
                        </div>
                        <p className="text-[11px] text-slate-500">{perm.description}</p>
                        {modeBlocked && (
                          <p className="mt-0.5 text-[10px] font-medium text-rose-600">
                            Disabled in {activeTenant.businessMode} mode
                          </p>
                        )}
                      </div>
                    </label>
                  );
                })}
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}
