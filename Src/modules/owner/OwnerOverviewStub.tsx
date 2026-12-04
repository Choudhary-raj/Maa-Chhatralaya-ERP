import { AuditLogCard } from '../../core/components/AuditLogCard';
import { PermissionGate } from '../../core/components/PermissionGate';
import { useAppSession } from '../../core/context/AppSessionContext';

export function OwnerOverviewStub() {
  const { activeTenant, activeBranchId, ownerApprovals, processOwnerApproval, overrideReason } =
    useAppSession();
  const isCombinedBranchView = activeBranchId === 'ALL';

  return (
    <div className="space-y-4">
      <div>
        <h2 className="text-lg font-bold text-slate-900">
          Hostel Owner / Admin — P&L, Penalty Waivers & Approvals
        </h2>
        <p className="text-xs text-slate-500">
          View Mode: <strong>{isCombinedBranchView ? 'Combined (All Branches)' : 'Single Branch'}</strong> • Business Mode: <strong>{activeTenant.businessMode}</strong>
        </p>
      </div>

      <PermissionGate
        permission="pnl.view"
        fallback={
          <div className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-xs text-rose-800">
            P&L aur Bank figures is role ke liye locked hain (Owner-only visibility).
          </div>
        }
      >
        <div className="grid gap-4 sm:grid-cols-3">
          <div className="rounded-xl border border-slate-200 bg-white p-4">
            <div className="text-xs text-slate-500">
              Gross Income ({isCombinedBranchView ? 'All Branches' : 'Selected Branch'})
            </div>
            <div className="mt-1 text-xl font-bold text-emerald-700">
              {isCombinedBranchView ? '₹7,45,000' : '₹5,10,000'}
            </div>
          </div>
          <div className="rounded-xl border border-slate-200 bg-white p-4">
            <div className="text-xs text-slate-500">Mess + Hostel Expenses</div>
            <div className="mt-1 text-xl font-bold text-slate-900">
              {isCombinedBranchView ? '₹4,12,000' : '₹2,84,000'}
            </div>
          </div>
          <div className="rounded-xl border border-slate-200 bg-white p-4">
            <div className="text-xs text-slate-500">Net Profit (P&L)</div>
            <div className="mt-1 text-xl font-bold text-indigo-700">
              {isCombinedBranchView ? '₹3,33,000' : '₹2,26,000'}
            </div>
          </div>
        </div>
      </PermissionGate>

      <PermissionGate permission="fees.approve_discount">
        <div className="rounded-xl border border-slate-200 bg-white p-4">
          <h3 className="text-sm font-semibold text-slate-900">
            Owner Rule, Discount & PDC Penalty Approvals
          </h3>
          <p className="mt-0.5 text-[11px] text-slate-500">
            Neeche Audit card mein optional reason likh kar approve/waive karein — har override Tenant Audit Log mein save hoga.
          </p>
          <div className="mt-3 space-y-2">
            {ownerApprovals.map((item) => (
              <div
                key={item.id}
                className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-slate-100 bg-slate-50 p-3 text-xs"
              >
                <div>
                  <div className="font-semibold text-slate-900">{item.title}</div>
                  <div className="text-slate-500">
                    Amount: ₹{item.amount.toLocaleString('en-IN')} • Status:{' '}
                    <strong>{item.status}</strong>
                  </div>
                </div>
                {item.status === 'PENDING' ? (
                  <button
                    type="button"
                    onClick={() => processOwnerApproval(item.id, overrideReason || undefined)}
                    className="rounded-lg bg-indigo-600 px-3 py-1.5 font-semibold text-white hover:bg-indigo-700"
                  >
                    {item.kind === 'PDC_PENALTY_WAIVER' ? 'Waive Penalty' : 'Approve Discount'}
                  </button>
                ) : (
                  <span className="rounded-full bg-emerald-100 px-2.5 py-1 font-semibold text-emerald-800">
                    {item.status} ✓
                  </span>
                )}
              </div>
            ))}
          </div>
        </div>
      </PermissionGate>

      <AuditLogCard
        forcedScope="TENANT"
        categories={['PENALTY_RULE', 'PERMISSION', 'SCOPE']}
        title="Owner & Tenant Governance Audit Log"
      />
    </div>
  );
}
