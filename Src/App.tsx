import { AuthProvider, useAuth } from './core/auth/AuthContext';
import { LoginPage } from './modules/auth/LoginPage';
import { AppSessionProvider, useAppSession } from './core/context/AppSessionContext';
import { canAccessModule } from './core/permissions/evaluateAccess';
import { AppShell } from './layouts/AppShell';
import { ErpShell } from './layouts/ErpShell';
import { SandboxOverview } from './modules/SandboxOverview';
import { RunnerRouteStub } from './modules/delivery/RunnerRouteStub';
import { MessKitchenStub } from './modules/mess/MessKitchenStub';
import { OwnerOverviewStub } from './modules/owner/OwnerOverviewStub';
import { ParentStudentStub } from './modules/portal/ParentStudentStub';
import { StaffDirectoryPage } from './modules/staff-roles/StaffDirectoryPage';
import { TenantPlansPage } from './modules/super-admin/TenantPlansPage';
import { WardenDeskStub } from './modules/warden/WardenDeskStub';

function ActiveModuleRenderer() {
  const { activeModule, activeUser, activeTenant, setActiveModule } = useAppSession();
  const access = canAccessModule(activeUser, activeModule, activeTenant.businessMode);

  if (!access.allowed) {
    return (
      <div className="rounded-xl border border-amber-200 bg-amber-50 p-5 text-xs text-amber-900">
        <div className="text-sm font-bold">Module Restricted or Hidden</div>
        <p className="mt-1">{access.reason}</p>
        <button
          type="button"
          onClick={() => setActiveModule('sandbox_overview')}
          className="mt-3 rounded-lg bg-amber-700 px-3 py-1.5 font-semibold text-white"
        >
          Go to Access & Mode Overview
        </button>
      </div>
    );
  }

  switch (activeModule) {
    case 'sandbox_overview':
      return <SandboxOverview />;
    case 'super_admin_tenants':
      return <TenantPlansPage />;
    case 'staff_roles':
      return <StaffDirectoryPage />;
    case 'owner_pnl':
      return <OwnerOverviewStub />;
    case 'rooms_beds':
    case 'admissions_fees':
    case 'attendance_gatepass':
      return <WardenDeskStub />;
    case 'mess_kitchen':
      return <MessKitchenStub />;
    case 'delivery_routes':
      return <RunnerRouteStub />;
    case 'parent_portal':
      return <ParentStudentStub />;
    default:
      return <SandboxOverview />;
  }
}

/** The original prototype (mock data and role simulator), kept intact. Not part of the real ERP. */
function SandboxApp() {
  return (
    <AppSessionProvider>
      <AppShell>
        <ActiveModuleRenderer />
      </AppShell>
    </AppSessionProvider>
  );
}

/** Development builds only: open the prototype at /#sandbox (still requires sign-in). Never in production. */
export function isSandboxRequested(): boolean {
  return import.meta.env.DEV && window.location.hash === '#sandbox';
}

function AuthenticatedApp() {
  const { status } = useAuth();
  if (status !== 'authenticated') {
    return <LoginPage />;
  }
  return isSandboxRequested() ? <SandboxApp /> : <ErpShell />;
}

export function App() {
  return (
    <AuthProvider>
      <AuthenticatedApp />
    </AuthProvider>
  );
}

export default App;
