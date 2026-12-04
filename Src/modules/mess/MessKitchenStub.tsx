import { AuditLogCard } from '../../core/components/AuditLogCard';
import { useAppSession } from '../../core/context/AppSessionContext';
import type { LunchLocation, MealSelection } from '../../types/operations';

export function MessKitchenStub() {
  const {
    activeTenant,
    students,
    toggleOnlyStay,
    toggleStudentMeal,
    setStudentLunchLocation,
    toggleStudentLeave,
    toggleSaasFeature,
  } = useAppSession();

  const { businessMode, saasFeatures } = activeTenant;
  const visibleStudents = students.filter((s) => {
    if (businessMode === 'ONLY_HOSTEL') return s.memberType === 'HOSTEL_RESIDENT';
    if (businessMode === 'ONLY_MESS') return s.memberType === 'EXTERNAL_MESS' || !s.meals.onlyStay;
    return true;
  });

  const activeStudents = visibleStudents.filter((s) => !s.leave.onLeave && !s.meals.onlyStay);
  const onLeaveCount = visibleStudents.filter((s) => s.leave.onLeave && !s.meals.onlyStay).length;

  const counts = {
    breakfast: activeStudents.filter((s) => s.meals.breakfast).length,
    lunch: activeStudents.filter((s) => s.meals.lunch).length,
    snacks: activeStudents.filter((s) => s.meals.snacks).length,
    dinner: activeStudents.filter((s) => s.meals.dinner).length,
  };

  const lunchSplit = {
    dining: activeStudents.filter((s) => s.meals.lunch && s.lunchLocation === 'HOSTEL_DINING').length,
    schoolBulk: activeStudents.filter((s) => s.meals.lunch && s.lunchLocation === 'SCHOOL_BULK').length,
    tiffin: activeStudents.filter((s) => s.meals.lunch && s.lunchLocation === 'INDIVIDUAL_TIFFIN').length,
  };

  const showDeliveryLocations =
    businessMode !== 'ONLY_HOSTEL' && saasFeatures.lunchContainerDelivery;

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h2 className="text-lg font-bold text-slate-900">
            Mess / Kitchen — 2-Step Meal Plan, Leave Auto-Deduction & Lunch Split
          </h2>
          <p className="text-xs text-slate-500">
            Only Stay ya independent meals select karein. Leave par jaate hi meal counts apne aap ghatenge.
          </p>
        </div>

        <label className="flex cursor-pointer items-center gap-2 rounded-lg border border-slate-200 bg-white px-3 py-1.5 text-xs font-medium">
          <input
            type="checkbox"
            checked={saasFeatures.lunchContainerDelivery}
            onChange={() => toggleSaasFeature('lunchContainerDelivery')}
            className="h-3.5 w-3.5 rounded text-indigo-600"
          />
          <span>Lunch/Container Delivery Active</span>
        </label>
      </div>

      <div className="grid gap-3 sm:grid-cols-4">
        {[
          { label: 'Breakfast', count: counts.breakfast },
          { label: 'Lunch (Active)', count: counts.lunch },
          { label: 'Evening Snacks', count: counts.snacks },
          { label: 'Dinner', count: counts.dinner },
        ].map((meal) => (
          <div key={meal.label} className="rounded-xl border border-slate-200 bg-white p-3.5">
            <div className="flex items-center justify-between text-xs text-slate-500">
              <span>{meal.label}</span>
              {onLeaveCount > 0 && (
                <span className="rounded bg-amber-100 px-1.5 py-0.5 text-[10px] font-semibold text-amber-800">
                  {onLeaveCount} on leave
                </span>
              )}
            </div>
            <div className="mt-1 text-xl font-bold text-slate-900">{meal.count}</div>
          </div>
        ))}
      </div>

      <div className="rounded-xl border border-slate-200 bg-white p-4">
        <h3 className="text-sm font-semibold text-slate-900">Lunch Location Headcount Split</h3>
        <div className="mt-3 grid gap-3 text-xs sm:grid-cols-3">
          <div className="rounded-lg bg-slate-50 p-3">
            <div className="text-slate-500">Hostel Dining Hall</div>
            <div className="mt-1 text-base font-bold text-slate-900">{lunchSplit.dining} plates</div>
          </div>
          {showDeliveryLocations ? (
            <>
              <div className="rounded-lg bg-indigo-50 p-3">
                <div className="text-indigo-700">School Bulk Container</div>
                <div className="mt-1 text-base font-bold text-indigo-900">
                  {lunchSplit.schoolBulk} packs
                </div>
              </div>
              <div className="rounded-lg bg-amber-50 p-3">
                <div className="text-amber-700">Individual Tiffin</div>
                <div className="mt-1 text-base font-bold text-amber-900">
                  {lunchSplit.tiffin} tiffins
                </div>
              </div>
            </>
          ) : (
            <div className="rounded-lg border border-dashed border-slate-200 p-3 text-slate-400 sm:col-span-2">
              School Bulk / Individual Tiffin delivery off hai ({businessMode} / Delivery toggle OFF).
            </div>
          )}
        </div>
      </div>

      <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white">
        <table className="w-full text-left text-xs">
          <thead className="border-b border-slate-200 bg-slate-50 text-slate-600">
            <tr>
              <th className="px-3 py-2.5 font-semibold">Student / Member</th>
              <th className="px-3 py-2.5 font-semibold">Only Stay</th>
              <th className="px-3 py-2.5 font-semibold">Meals (B / L / S / D)</th>
              <th className="px-3 py-2.5 font-semibold">Lunch Location</th>
              <th className="px-3 py-2.5 font-semibold">Leave Status</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {visibleStudents.map((stu) => {
              const mealKeys: (keyof Omit<MealSelection, 'onlyStay'>)[] = [
                'breakfast',
                'lunch',
                'snacks',
                'dinner',
              ];
              return (
                <tr key={stu.id} className={stu.leave.onLeave ? 'bg-amber-50/40' : ''}>
                  <td className="px-3 py-2.5">
                    <div className="font-semibold text-slate-900">{stu.name}</div>
                    <div className="text-[11px] text-slate-500">
                      {stu.memberType === 'HOSTEL_RESIDENT' ? stu.floorLabel : 'External Mess'}
                    </div>
                  </td>
                  <td className="px-3 py-2.5">
                    <label className="inline-flex cursor-pointer items-center gap-1.5">
                      <input
                        type="checkbox"
                        checked={stu.meals.onlyStay}
                        onChange={() => toggleOnlyStay(stu.id)}
                        className="h-3.5 w-3.5 rounded text-indigo-600"
                      />
                      <span className="text-[11px] font-medium">Only Stay</span>
                    </label>
                  </td>
                  <td className="px-3 py-2.5">
                    <div className="flex flex-wrap gap-2">
                      {mealKeys.map((mk) => (
                        <label
                          key={mk}
                          className={`inline-flex items-center gap-1 capitalize ${
                            stu.meals.onlyStay ? 'opacity-40' : 'cursor-pointer'
                          }`}
                        >
                          <input
                            type="checkbox"
                            disabled={stu.meals.onlyStay}
                            checked={stu.meals[mk]}
                            onChange={() => toggleStudentMeal(stu.id, mk)}
                            className="h-3.5 w-3.5 rounded text-indigo-600"
                          />
                          <span className="text-[11px]">{mk[0].toUpperCase()}</span>
                        </label>
                      ))}
                    </div>
                  </td>
                  <td className="px-3 py-2.5">
                    <select
                      disabled={stu.meals.onlyStay || !stu.meals.lunch}
                      value={stu.lunchLocation}
                      onChange={(e) =>
                        setStudentLunchLocation(stu.id, e.target.value as LunchLocation)
                      }
                      className="rounded border border-slate-200 bg-white px-2 py-1 text-[11px] disabled:opacity-40"
                    >
                      <option value="HOSTEL_DINING">Hostel Dining</option>
                      <option value="SCHOOL_BULK">School Bulk Container</option>
                      <option value="INDIVIDUAL_TIFFIN">Individual Tiffin</option>
                    </select>
                  </td>
                  <td className="px-3 py-2.5">
                    <button
                      type="button"
                      onClick={() => toggleStudentLeave(stu.id)}
                      className={`rounded-md px-2.5 py-1 text-[11px] font-semibold ${
                        stu.leave.onLeave
                          ? 'bg-amber-600 text-white'
                          : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
                      }`}
                    >
                      {stu.leave.onLeave ? 'On Leave (Return)' : 'Mark Leave'}
                    </button>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>

      <AuditLogCard categories={['MEAL', 'LEAVE', 'SAAS_TOGGLE']} title="Mess & Leave Audit Log" />
    </div>
  );
}
