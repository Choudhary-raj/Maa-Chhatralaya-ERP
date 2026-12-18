import { describe, expect, it } from 'vitest';
import type { BranchAttendanceSummaryDto, BranchDto, PendingAttendanceDto } from '../../core/api';
import { calendarDate, defaultBranchId, reconcileToday } from './attendanceToday';

const summary = (over: Partial<BranchAttendanceSummaryDto> = {}): BranchAttendanceSummaryDto => ({
  branchId: 1,
  presentCount: 7,
  absentCount: 2,
  totalMarked: 9,
  markedAttendancePercentage: 77.78,
  markedAttendancePercentageLabel: 'Marked Attendance Percentage',
  date: '2026-12-18T00:00:00',
  ...over,
});
const pending = (over: Partial<PendingAttendanceDto> = {}): PendingAttendanceDto => ({
  branchId: 1,
  date: '2026-12-18T00:00:00',
  timeZone: 'Asia/Kolkata',
  eligibleStudents: 12,
  markedCount: 9,
  pendingCount: 3,
  students: [],
  ...over,
});
const branch = (over: Partial<BranchDto>): BranchDto => ({
  branchId: 1, tenantId: 1, hostelId: 10, branchCode: 'B', branchName: 'B', isActive: true, isMainBranch: false, ...over,
});

describe('calendarDate', () => {
  it('keeps the date as written', () => {
    expect(calendarDate('2026-12-18T00:00:00')).toBe('2026-12-18');
    expect(calendarDate('2026-12-18')).toBe('2026-12-18');
  });
  it('rejects non-dates', () => {
    expect(calendarDate('')).toBeNull();
    expect(calendarDate('18/12/2026')).toBeNull();
  });
});

describe('reconcileToday', () => {
  it('combines matching responses, keeping marked and pending counts apart', () => {
    expect(reconcileToday(1, summary(), pending())).toEqual({
      ok: true, date: '2026-12-18', timeZone: 'Asia/Kolkata',
      present: 7, absent: 2, totalMarked: 9, eligible: 12, pending: 3,
    });
  });
  it('shows nothing when the days differ', () => {
    const r = reconcileToday(1, summary({ date: '2026-12-17T00:00:00' }), pending());
    expect(r.ok).toBe(false);
  });
  it('shows nothing when a branch differs', () => {
    expect(reconcileToday(1, summary({ branchId: 2 }), pending()).ok).toBe(false);
    expect(reconcileToday(1, summary(), pending({ branchId: 2 })).ok).toBe(false);
    expect(reconcileToday(2, summary(), pending()).ok).toBe(false);
  });
  it('shows nothing when a date is unreadable', () => {
    expect(reconcileToday(1, summary({ date: 'x' }), pending()).ok).toBe(false);
  });
});

describe('defaultBranchId', () => {
  it('prefers a usable main branch, then the first usable one', () => {
    expect(defaultBranchId([branch({ branchId: 1 }), branch({ branchId: 2, isMainBranch: true })])).toBe(2);
    expect(defaultBranchId([branch({ branchId: 1, isActive: false }), branch({ branchId: 3 })])).toBe(3);
  });
  it('returns null when none is usable', () => {
    expect(defaultBranchId([])).toBeNull();
    expect(defaultBranchId([branch({ hostelId: null })])).toBeNull();
  });
});
