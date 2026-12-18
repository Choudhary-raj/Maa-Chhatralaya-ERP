import { useMemo, useState } from 'react';
import { Home, LogOut } from 'lucide-react';
import { useAuth } from '../core/auth/AuthContext';
import { visibleModules, type ErpModuleId } from '../core/erp/modules';
import { HomePage } from '../modules/home/HomePage';

type ActiveId = 'home' | ErpModuleId;

/**
 * The real, permission-aware ERP shell. It is independent of the sandbox prototype: no mock tenants, staff,
 * role simulator or business-mode switches. Navigation lists only implemented modules the backend granted.
 */
export function ErpShell() {
  const { user, permissions, logout } = useAuth();
  const modules = useMemo(() => visibleModules(permissions), [permissions]);
  const [activeId, setActiveId] = useState<ActiveId>('home');

  // If access to the open module disappears (e.g. after a refresh), fall back to Home instead of rendering it.
  const activeModule = activeId === 'home' ? null : (modules.find((m) => m.id === activeId) ?? null);
  const current: ActiveId = activeModule ? activeModule.id : 'home';

  const navButton = (id: ActiveId, label: string, icon?: React.ReactNode) => {
    const selected = current === id;
    return (
      <li key={id} className="shrink-0 md:shrink">
        <button
          type="button"
          aria-current={selected ? 'page' : undefined}
          onClick={() => setActiveId(id)}
          className={`flex w-full items-center gap-2 whitespace-nowrap rounded-lg px-3 py-2 text-left text-xs font-medium transition ${
            selected ? 'bg-indigo-600 text-white shadow-xs' : 'text-slate-700 hover:bg-slate-100'
          }`}
        >
          {icon}
          {label}
        </button>
      </li>
    );
  };

  return (
    <div className="flex min-h-screen flex-col bg-slate-50">
      <header className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-200 bg-white px-3 py-2.5 sm:px-4">
        <div className="flex items-center gap-2.5">
          <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-indigo-600 text-sm font-bold text-white">
            MC
          </div>
          <h1 className="text-sm font-semibold text-slate-900">Maa Chhatralaya ERP</h1>
        </div>
        <div className="flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-2.5 py-1.5">
          <span className="text-xs font-semibold text-slate-800" data-testid="signed-in-user">
            {user?.username}
          </span>
          {user?.roleCode && (
            <span className="rounded bg-slate-100 px-1.5 py-0.5 text-[11px] text-slate-600" data-testid="signed-in-role">
              {user.roleCode}
            </span>
          )}
          <button
            type="button"
            onClick={() => void logout()}
            className="flex items-center gap-1 rounded px-1.5 py-0.5 text-[11px] font-semibold text-rose-700 hover:bg-rose-50"
          >
            <LogOut className="h-3 w-3" />
            Sign out
          </button>
        </div>
      </header>

      <div className="flex flex-1 flex-col md:flex-row">
        <nav aria-label="Main" className="border-b border-slate-200 bg-white p-2 md:w-60 md:shrink-0 md:border-r md:border-b-0 md:p-3">
          <ul className="flex gap-1 overflow-x-auto md:flex-col md:overflow-visible">
            {navButton('home', 'Home', <Home className="h-3.5 w-3.5" />)}
            {modules.map((module) => navButton(module.id, module.label))}
          </ul>
        </nav>
        <main className="min-w-0 flex-1 overflow-y-auto p-3 sm:p-5">
          {activeModule ? activeModule.render() : <HomePage onOpen={setActiveId} />}
        </main>
      </div>
    </div>
  );
}
