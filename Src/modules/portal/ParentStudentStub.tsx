import { useState } from 'react';
import { AuditLogCard } from '../../core/components/AuditLogCard';
import { useAppSession } from '../../core/context/AppSessionContext';

export function ParentStudentStub() {
  const { activeTenant, students, leaveAlerts, routeDeliveries, toggleStudentLeave } =
    useAppSession();
  const isMessOnly = activeTenant.businessMode === 'ONLY_MESS';
  const ward = students[0];
  const wardRoute = routeDeliveries.find((r) => r.routeId === ward?.routeId);

  const [outTime, setOutTime] = useState(ward?.leave.outTime ?? '08:30 AM');
  const [leaveDate, setLeaveDate] = useState(ward?.leave.leaveDate ?? '2026-12-02');
  const [expectedReturnDate, setExpectedReturnDate] = useState(
    ward?.leave.expectedReturnDate ?? '2026-12-04'
  );
  const [notes, setNotes] = useState(ward?.leave.notes ?? 'Parent approved leave');

  return (
    <div className="space-y-4">
      <div>
        <h2 className="text-lg font-bold text-slate-900">
          Parent / Student Portal — Live Leave Alerts & Lunch Updates
        </h2>
        <p className="text-xs text-slate-500">
          Leave entry par real-time parent alert (out time, leave date, expected return date, notes) aur live lunch delivery status.
        </p>
      </div>

      <div className="grid gap-3 sm:grid-cols-2">
        {!isMessOnly && (
          <div className="rounded-xl border border-slate-200 bg-white p-4 text-xs">
            <div className="font-semibold text-slate-900">Ward Attendance & Gate Pass</div>
            <p className="mt-1 text-slate-600">
              {ward.name}: {ward.leave.onLeave ? 'Currently ON LEAVE' : 'Morning Departure Present (08:25 AM)'} •{' '}
              Gate Pass: {activeTenant.saasFeatures.strictGatePass ? 'Strict' : 'Simplified'}
            </p>
          </div>
        )}
        <div className="rounded-xl border border-slate-200 bg-white p-4 text-xs">
          <div className="font-semibold text-slate-900">Lunch Delivery Update</div>
          <p className="mt-1 text-slate-600">
            {ward.meals.onlyStay
              ? 'Only Stay selected (no mess lunch)'
              : wardRoute?.delivered
                ? `Delivered (${wardRoute.routeName}) at ${wardRoute.deliveredAt}`
                : `Scheduled: ${ward.lunchLocation} (Awaiting runner confirmation)`}
          </p>
        </div>
      </div>

      {/* Quick Leave Trigger with Real-Time Parent Alert */}
      <div className="rounded-xl border border-slate-200 bg-white p-4 text-xs">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h3 className="text-sm font-semibold text-slate-900">
            Leave Entry & Real-Time Parent Alert ({ward.name})
          </h3>
          <span
            className={`rounded-full px-2 py-0.5 text-[11px] font-semibold ${
              activeTenant.saasFeatures.immediateLeaveAlert
                ? 'bg-emerald-100 text-emerald-800'
                : 'bg-slate-100 text-slate-600'
            }`}
          >
            Immediate Leave Alert: {activeTenant.saasFeatures.immediateLeaveAlert ? 'ON' : 'OFF'}
          </span>
        </div>

        <div className="mt-3 grid gap-2 sm:grid-cols-4">
          <input
            type="text"
            value={outTime}
            onChange={(e) => setOutTime(e.target.value)}
            placeholder="Out Time"
            className="rounded border border-slate-200 px-2.5 py-1.5"
          />
          <input
            type="date"
            value={leaveDate}
            onChange={(e) => setLeaveDate(e.target.value)}
            className="rounded border border-slate-200 px-2.5 py-1.5"
          />
          <input
            type="date"
            value={expectedReturnDate}
            onChange={(e) => setExpectedReturnDate(e.target.value)}
            className="rounded border border-slate-200 px-2.5 py-1.5"
          />
          <input
            type="text"
            value={notes}
            onChange={(e) => setNotes(e.target.value)}
            placeholder="Approval / Notes"
            className="rounded border border-slate-200 px-2.5 py-1.5"
          />
        </div>
        <button
          type="button"
          onClick={() =>
            toggleStudentLeave(ward.id, { outTime, leaveDate, expectedReturnDate, notes })
          }
          className={`mt-3 rounded-lg px-3.5 py-1.5 font-semibold text-white ${
            ward.leave.onLeave ? 'bg-emerald-600' : 'bg-amber-600'
          }`}
        >
          {ward.leave.onLeave ? 'Mark Returned (Restore Meals)' : 'Submit Leave & Dispatch Alert'}
        </button>
      </div>

      {/* Parent Leave Alert Log */}
      <div className="rounded-xl border border-slate-200 bg-white p-4">
        <h3 className="text-sm font-semibold text-slate-900">Parent Leave Alert Feed</h3>
        <div className="mt-2.5 space-y-2">
          {leaveAlerts.map((alert) => (
            <div
              key={alert.id}
              className="rounded-lg border border-amber-200 bg-amber-50/60 p-3 text-xs"
            >
              <div className="flex flex-wrap items-center justify-between gap-2">
                <strong className="text-slate-900">{alert.studentName}</strong>
                <span
                  className={`rounded px-2 py-0.5 text-[10px] font-bold ${
                    alert.alertStatus === 'SENT_REALTIME'
                      ? 'bg-emerald-100 text-emerald-800'
                      : 'bg-slate-200 text-slate-700'
                  }`}
                >
                  {alert.alertStatus === 'SENT_REALTIME'
                    ? `Alert Sent @ ${alert.dispatchedAt}`
                    : 'Alert Skipped (Setting OFF)'}
                </span>
              </div>
              <div className="mt-1 text-slate-700">
                Out Time: <strong>{alert.outTime}</strong> • Leave Date:{' '}
                <strong>{alert.leaveDate}</strong> • Expected Return:{' '}
                <strong>{alert.expectedReturnDate}</strong>
              </div>
              <div className="mt-0.5 text-slate-600">Notes: {alert.notes}</div>
            </div>
          ))}
        </div>
      </div>

      <AuditLogCard categories={['LEAVE', 'DELIVERY']} title="Portal Leave & Delivery Audit Log" />
    </div>
  );
}
