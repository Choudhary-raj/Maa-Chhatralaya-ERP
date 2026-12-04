import { AuditLogCard } from '../../core/components/AuditLogCard';
import { useAppSession } from '../../core/context/AppSessionContext';

export function RunnerRouteStub() {
  const {
    activeTenant,
    activeUser,
    students,
    routeDeliveries,
    confirmRouteDelivery,
    adjustEmptyContainerReturn,
  } = useAppSession();

  const tenantRouteIds = activeTenant.branches.flatMap((b) => b.routes.map((r) => r.id));
  const visibleDeliveries = routeDeliveries.filter(
    (rd) =>
      tenantRouteIds.includes(rd.routeId) &&
      (activeUser.scope.routeIds.length === 0 || activeUser.scope.routeIds.includes(rd.routeId))
  );

  if (!activeTenant.saasFeatures.lunchContainerDelivery) {
    return (
      <div className="space-y-4">
        <div className="rounded-xl border border-amber-200 bg-amber-50 p-4 text-xs text-amber-900">
          Lunch / Container Delivery is currently turned <strong>OFF</strong> for this{' '}
          {activeTenant.saasFeatures.setupPreset} setup.
        </div>
        <AuditLogCard categories={['DELIVERY', 'SAAS_TOGGLE']} />
      </div>
    );
  }

  return (
    <div className="space-y-4">
      <div>
        <h2 className="text-lg font-bold text-slate-900">
          Delivery Staff (Runner) — One-Touch Delivery & Empty Container Return
        </h2>
        <p className="text-xs text-slate-500">
          Active lunch headcounts leave deduction ke baad auto-sync hote hain.
        </p>
      </div>

      <div className="space-y-2.5">
        {visibleDeliveries.map((route) => {
          const activeLunchForRoute = students.filter(
            (s) =>
              !s.leave.onLeave &&
              !s.meals.onlyStay &&
              s.meals.lunch &&
              s.routeId === route.routeId
          ).length;
          const totalDispatched = Math.max(activeLunchForRoute, route.dispatchedCount);
          const pendingReturn = Math.max(0, totalDispatched - route.emptyReturnedCount);

          return (
            <div
              key={route.routeId}
              className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-200 bg-white p-4 text-xs"
            >
              <div>
                <div className="font-semibold text-slate-900">{route.routeName}</div>
                <div className="mt-0.5 text-slate-500">
                  Active Lunch Packs: <strong>{activeLunchForRoute}</strong> • Empty Returned:{' '}
                  <strong>
                    {route.emptyReturnedCount}/{totalDispatched}
                  </strong>
                  {route.delivered && route.deliveredAt && (
                    <span className="ml-2 text-emerald-700">
                      • Delivered at {route.deliveredAt}
                    </span>
                  )}
                </div>
              </div>

              <div className="flex flex-wrap items-center gap-2">
                <button
                  type="button"
                  onClick={() => confirmRouteDelivery(route.routeId)}
                  className={`rounded-lg px-3 py-1.5 font-semibold ${
                    route.delivered
                      ? 'bg-emerald-600 text-white'
                      : 'bg-indigo-600 text-white hover:bg-indigo-700'
                  }`}
                >
                  {route.delivered ? 'Delivered ✓' : 'Confirm Delivery'}
                </button>
                <div className="flex items-center gap-1 rounded-lg border border-slate-200 bg-slate-50 px-2 py-1">
                  <span className="text-[11px] text-slate-600">Empty Return:</span>
                  <button
                    type="button"
                    onClick={() => adjustEmptyContainerReturn(route.routeId, -1)}
                    className="rounded bg-white px-2 py-0.5 font-bold ring-1 ring-slate-200"
                  >
                    -
                  </button>
                  <button
                    type="button"
                    onClick={() => adjustEmptyContainerReturn(route.routeId, 1)}
                    className="rounded bg-white px-2 py-0.5 font-bold ring-1 ring-slate-200"
                  >
                    +
                  </button>
                </div>
                <span
                  className={`rounded-full px-2.5 py-1 font-semibold ${
                    pendingReturn === 0
                      ? 'bg-emerald-100 text-emerald-800'
                      : 'bg-amber-100 text-amber-800'
                  }`}
                >
                  {pendingReturn === 0 ? 'All Returned' : `${pendingReturn} Pending`}
                </span>
              </div>
            </div>
          );
        })}
      </div>

      <AuditLogCard categories={['DELIVERY']} title="Runner Delivery & Container Audit Log" />
    </div>
  );
}
