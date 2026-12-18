import type { BranchAttendanceSummaryDto, BranchDto, PendingAttendanceDto } from '../../core/api';
import { branchUnavailableReason } from './bulkAttendance';

/** "2026-12-18T00:00:00" -> "2026-12-18" with no Date/time-zone conversion; null when it is not a calendar date. */
export function calendarDate(iso: string): string | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})(?:$|T)/.exec(iso ?? '');
  return match ? `${match[1]}-${match[2]}-${match[3]}` : null;
}

export type TodayFigures =
  | {
      ok: true;
      /** Hostel-local calendar date both responses agree on ("YYYY-MM-DD"). */
      date: string;
      timeZone: string;
      /** Marked records (summary API). */
      present: number;
      absent: number;
      totalMarked: number;
      /** Students (pending API): eligible active students and those not yet marked. */
      eligible: number;
      pending: number;
    }
  | { ok: false; reason: string };

/**
 * Combines the two backend responses only when they describe the same branch and the same hostel-local day.
 * Otherwise NO figure is returned: unverified or mixed numbers are never shown.
 */
export function reconcileToday(
  branchId: number,
  summary: BranchAttendanceSummaryDto,
  pending: PendingAttendanceDto
): TodayFigures {
  if (summary.branchId !== branchId || pending.branchId !== branchId) {
    return { ok: false, reason: 'The server answered for a different branch than the one selected.' };
  }
  const summaryDate = calendarDate(summary.date);
  const pendingDate = calendarDate(pending.date);
  if (!summaryDate || !pendingDate) {
    return { ok: false, reason: 'The server returned a date that could not be read.' };
  }
  if (summaryDate !== pendingDate) {
    return { ok: false, reason: 'The attendance figures are for different days, so none are shown.' };
  }
  return {
    ok: true,
    date: pendingDate,
    timeZone: pending.timeZone,
    present: summary.presentCount,
    absent: summary.absentCount,
    totalMarked: summary.totalMarked,
    eligible: pending.eligibleStudents,
    pending: pending.pendingCount,
  };
}

/** Initial selection: the main branch if it can be used, else the first usable one, else none. */
export function defaultBranchId(branches: readonly BranchDto[]): number | null {
  const usable = branches.filter((b) => branchUnavailableReason(b) === null);
  return (usable.find((b) => b.isMainBranch) ?? usable[0])?.branchId ?? null;
}
