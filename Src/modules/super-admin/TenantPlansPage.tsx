import { AuditLogCard } from '../../core/components/AuditLogCard';
import { useAppSession } from '../../core/context/AppSessionContext';
import type { SubscriptionPlan } from '../../types/tenant';
import { PrivacyControlPanel } from './PrivacyControlPanel';

const PLANS: SubscriptionPlan[] = ['Basic', 'Pro', 'Enterprise'];

export function TenantPlansPage() {
  const { tenants, activeTenant, inspectTenantDataAsSuperAdmin, setTenantPlan } = useAppSession();

  return (
    <div className="space-y-5">
      <div>
        <h2 className="text-lg font-bold text-slate-900">
          Super Admin — SaaS Tenants, Data Inspection & Privacy
        </h2>
        <p className="text-xs text-slate-500">
          Kisi bhi tenant ko inspect karein, plan/validity badlein, aur isolated Platform Audit Log track karein.
        </p>
      </div>

      <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-2xs">
        <table className="w-full text-left text-xs">
          <thead className="border-b border-slate-200 bg-slate-50 text-slate-600">
            <tr>
              <th className="px-4 py-3 font-semibold">Tenant / Hostel</th>
              <th className="px-4 py-3 font-semibold">Business Mode</th>
              <th className="px-4 py-3 font-semibold">SaaS Plan</th>
              <th className="px-4 py-3 font-semibold">Validity</th>
              <th className="px-4 py-3 font-semibold">Privacy</th>
              <th className="px-4 py-3 font-semibold">Action</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {tenants.map((tenant) => {
              const isActive = tenant.id === activeTenant.id;
              return (
                <tr key={tenant.id} className={isActive ? 'bg-indigo-50/40' : ''}>
                  <td className="px-4 py-3 font-semibold text-slate-900">{tenant.name}</td>
                  <td className="px-4 py-3">
                    <span className="rounded bg-slate-100 px-2 py-0.5 font-medium text-slate-700">
                      {tenant.businessMode}
                    </span>
                  </td>
                  <td className="px-4 py-3">
                    <select
                      value={tenant.plan}
                      onChange={(e) => setTenantPlan(tenant.id, e.target.value as SubscriptionPlan)}
                      className="rounded border border-slate-200 bg-white px-2 py-1 text-xs font-medium"
                    >
                      {PLANS.map((plan) => (
                        <option key={plan} value={plan}>
                          {plan}
                        </option>
                      ))}
                    </select>
                  </td>
                  <td className="px-4 py-3 text-slate-600">{tenant.validityEnd}</td>
                  <td className="px-4 py-3">
                    <span className="rounded bg-rose-50 px-2 py-0.5 font-semibold text-rose-700">
                      {tenant.privacyMode}
                    </span>
                  </td>
                  <td className="px-4 py-3">
                    <button
                      type="button"
                      onClick={() => inspectTenantDataAsSuperAdmin(tenant.id)}
                      className={`rounded px-2.5 py-1 text-xs font-medium ${
                        isActive
                          ? 'bg-indigo-600 text-white'
                          : 'bg-slate-100 text-slate-700 hover:bg-slate-200'
                      }`}
                    >
                      {isActive ? 'Inspecting' : 'Inspect Data'}
                    </button>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>

      <PrivacyControlPanel tenant={activeTenant} />

      <AuditLogCard
        forcedScope="PLATFORM_SUPER_ADMIN"
        categories={['SUPPORT_ACCESS', 'PRIVACY', 'SAAS_TOGGLE']}
        title="Platform Super Admin Audit Log (Isolated)"
      />
    </div>
  );
}
