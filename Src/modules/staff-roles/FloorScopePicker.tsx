import { Building } from 'lucide-react';
import { useAppSession } from '../../core/context/AppSessionContext';
import type { StaffMember } from '../../types/roles';

interface FloorScopePickerProps {
  selectedStaff: StaffMember;
}

export function FloorScopePicker({ selectedStaff }: FloorScopePickerProps) {
  const { activeTenant, updateStaffBranches, updateStaffFloorAssignment } = useAppSession();
  const isMessOnly = activeTenant.businessMode === 'ONLY_MESS';
  const hasFloorRestriction = selectedStaff.scope.floorAssignments.length > 0;

  const toggleBranch = (branchId: string) => {
    if (selectedStaff.scope.branchIds === 'ALL') {
      updateStaffBranches(selectedStaff.id, [branchId]);
      return;
    }
    const exists = selectedStaff.scope.branchIds.includes(branchId);
    const next = exists
      ? selectedStaff.scope.branchIds.filter((id) => id !== branchId)
      : [...selectedStaff.scope.branchIds, branchId];
    updateStaffBranches(selectedStaff.id, next.length === 0 ? 'ALL' : next);
  };

  const toggleFloor = (branchId: string, buildingId: string, floorId: string) => {
    const existing = selectedStaff.scope.floorAssignments.find(
      (fa) => fa.branchId === branchId && fa.buildingId === buildingId
    );
    const currentFloors = existing?.floorIds ?? [];
    const nextFloors = currentFloors.includes(floorId)
      ? currentFloors.filter((id) => id !== floorId)
      : [...currentFloors, floorId];

    updateStaffFloorAssignment(
      selectedStaff.id,
      { branchId, buildingId, floorIds: nextFloors },
      true
    );
  };

  return (
    <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-2xs">
      <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
        <div>
          <h3 className="text-sm font-semibold text-slate-900">
            Branch & Floor-Wise Scope Assignment
          </h3>
          <p className="text-xs text-slate-500">
            Assistant Wardens ke liye specific Building/Floor lock karein.
          </p>
        </div>

        <div className="flex items-center gap-2">
          <button
            type="button"
            onClick={() => updateStaffBranches(selectedStaff.id, 'ALL')}
            className={`rounded-md px-2.5 py-1 text-xs font-medium ${
              selectedStaff.scope.branchIds === 'ALL'
                ? 'bg-indigo-600 text-white'
                : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
            }`}
          >
            All Branches
          </button>
          <button
            type="button"
            disabled={isMessOnly}
            onClick={() =>
              updateStaffFloorAssignment(
                selectedStaff.id,
                { branchId: activeTenant.branches[0]?.id ?? '', buildingId: '', floorIds: [] },
                false
              )
            }
            className={`rounded-md px-2.5 py-1 text-xs font-medium ${
              !hasFloorRestriction
                ? 'bg-emerald-600 text-white'
                : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
            } disabled:opacity-40`}
          >
            All Floors (Unrestricted)
          </button>
        </div>
      </div>

      {/* Branch Checkboxes */}
      <div className="mb-3 flex flex-wrap gap-2">
        {activeTenant.branches.map((branch) => {
          const allowed =
            selectedStaff.scope.branchIds === 'ALL' ||
            selectedStaff.scope.branchIds.includes(branch.id);
          return (
            <label
              key={branch.id}
              className="flex cursor-pointer items-center gap-2 rounded-lg border border-slate-200 bg-slate-50 px-3 py-1.5 text-xs font-medium text-slate-700"
            >
              <input
                type="checkbox"
                checked={allowed}
                onChange={() => toggleBranch(branch.id)}
                className="h-3.5 w-3.5 rounded border-slate-300 text-indigo-600"
              />
              <Building className="h-3.5 w-3.5 text-slate-400" />
              <span>{branch.name}</span>
            </label>
          );
        })}
      </div>

      {isMessOnly ? (
        <div className="rounded-lg border border-amber-200 bg-amber-50 p-3 text-xs text-amber-800">
          Hostel Floors hidden hain kyunki tenant abhi <strong>ONLY_MESS</strong> mode mein hai.
        </div>
      ) : (
        <div className="space-y-3">
          {activeTenant.branches.map((branch) =>
            branch.buildings.map((building) => {
              const fa = selectedStaff.scope.floorAssignments.find(
                (item) => item.branchId === branch.id && item.buildingId === building.id
              );
              const assignedFloors = fa?.floorIds ?? [];

              return (
                <div
                  key={`${branch.id}-${building.id}`}
                  className="rounded-lg border border-slate-100 bg-slate-50 p-3"
                >
                  <div className="mb-2 text-xs font-semibold text-slate-700">
                    {branch.name} → {building.name}
                  </div>
                  <div className="flex flex-wrap gap-2">
                    {building.floors.map((floor) => {
                      const checked = assignedFloors.includes(floor.id);
                      return (
                        <label
                          key={floor.id}
                          className={`flex cursor-pointer items-center gap-2 rounded-md border px-2.5 py-1.5 text-xs transition ${
                            checked
                              ? 'border-indigo-300 bg-indigo-50 font-semibold text-indigo-900'
                              : 'border-slate-200 bg-white text-slate-600'
                          }`}
                        >
                          <input
                            type="checkbox"
                            checked={checked}
                            onChange={() => toggleFloor(branch.id, building.id, floor.id)}
                            className="h-3.5 w-3.5 rounded border-slate-300 text-indigo-600"
                          />
                          <span>{floor.name}</span>
                          <span className="text-[10px] text-slate-400">
                            ({floor.capacity} beds)
                          </span>
                        </label>
                      );
                    })}
                  </div>
                </div>
              );
            })
          )}
        </div>
      )}
    </div>
  );
}
