import { Lock } from 'lucide-react';
import { SIDEBAR_NAV_ITEMS } from '../config/modeMatrix';
import { useAppSession } from '../core/context/AppSessionContext';
import { canAccessModule } from '../core/permissions/evaluateAccess';

export function DynamicSidebar() {
  const { activeTenant, activeUser, activeModule, setActiveModule } = useAppSession();

  const evaluated = SIDEBAR_NAV_ITEMS.map((item) => ({
    ...item,
    access: canAccessModule(activeUser, item.id, activeTenant.businessMode),
  }));

  const visibleItems = evaluated.filter((item) => item.access.allowed);
  const blockedItems = evaluated.filter((item) => !item.access.allowed);

  return (
    <aside className="flex w-68 shrink-0 flex-col justify-between border-r border-slate-200 bg-white p-3">
      <div className="space-y-4">
        <div>
          <p className="px-2 pb-1.5 text-[11px] font-semibold tracking-wider text-slate-400 uppercase">
            Active Modules ({visibleItems.length})
          </p>
          <nav className="space-y-1">
            {visibleItems.map((item) => {
              const selected = activeModule === item.id;
              return (
                <button
                  key={item.id}
                  type="button"
                  onClick={() => setActiveModule(item.id)}
                  className={`flex w-full items-center justify-between rounded-lg px-3 py-2 text-left text-xs font-medium transition ${
                    selected
                      ? 'bg-indigo-600 text-white shadow-xs'
                      : 'text-slate-700 hover:bg-slate-100'
                  }`}
                >
                  <span>{item.label}</span>
                  {item.badge && (
                    <span
                      className={`rounded px-1.5 py-0.5 text-[10px] ${
                        selected ? 'bg-indigo-500 text-white' : 'bg-slate-100 text-slate-500'
                      }`}
                    >
                      {item.badge}
                    </span>
                  )}
                </button>
              );
            })}
          </nav>
        </div>

        {blockedItems.length > 0 && (
          <div className="border-t border-slate-100 pt-3">
            <p className="px-2 pb-1.5 text-[11px] font-semibold tracking-wider text-slate-400 uppercase">
              Hidden / Restricted ({blockedItems.length})
            </p>
            <div className="space-y-1">
              {blockedItems.map((item) => (
                <div
                  key={item.id}
                  title={item.access.reason}
                  className="flex items-center justify-between rounded-lg bg-slate-50 px-3 py-1.5 text-[11px] text-slate-400"
                >
                  <span className="truncate">{item.label}</span>
                  <Lock className="h-3 w-3 shrink-0 text-slate-300" />
                </div>
              ))}
            </div>
          </div>
        )}
      </div>

      <div className="rounded-lg border border-slate-200 bg-slate-50 p-2.5 text-[11px] text-slate-600">
        <div className="font-semibold text-slate-800">{activeUser.name}</div>
        <div>{activeUser.title}</div>
        <div className="mt-1 text-[10px] text-slate-500">
          Floor Scope:{' '}
          {activeUser.scope.floorAssignments.length === 0
            ? 'All Permitted Floors'
            : activeUser.scope.floorAssignments
                .map((fa) => `${fa.floorIds.length} floor(s)`)
                .join(', ')}
        </div>
      </div>
    </aside>
  );
}
