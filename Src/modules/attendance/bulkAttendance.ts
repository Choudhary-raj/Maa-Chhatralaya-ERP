import type { BulkMarkEntry, PendingStudentDto } from '../../core/api';

/** Backend limit per bulk request (BulkMarkAttendanceRequest.MaxEntries). */
export const MAX_BATCH = 500;

export type Mark = 'present' | 'absent';
/** Only students the user explicitly marked appear here. A missing key means "not selected" (stays pending). */
export type Selections = ReadonlyMap<number, Mark>;

export interface SelectionCounts {
  present: number;
  absent: number;
  total: number;
}

export function countSelections(selections: Selections): SelectionCounts {
  let present = 0;
  let absent = 0;
  for (const mark of selections.values()) {
    if (mark === 'present') present += 1;
    else absent += 1;
  }
  return { present, absent, total: present + absent };
}

/** Sets a student's mark; choosing the same mark again clears it (back to unselected, never auto-absent). */
export function toggleMark(selections: Selections, studentId: number, mark: Mark): Selections {
  const next = new Map(selections);
  if (next.get(studentId) === mark) next.delete(studentId);
  else next.set(studentId, mark);
  return next;
}

/** Explicit "mark all present" convenience: at most MAX_BATCH students, never touches absent marks. */
export function markAllPresent(students: readonly PendingStudentDto[], selections: Selections): Selections {
  const next = new Map(selections);
  let count = countSelections(next).total;
  for (const student of students) {
    if (next.has(student.studentId)) continue;
    if (count >= MAX_BATCH) break;
    next.set(student.studentId, 'present');
    count += 1;
  }
  return next;
}

/** Drops selections for students that are no longer pending (e.g. marked by someone else). */
export function pruneSelections(selections: Selections, students: readonly PendingStudentDto[]): Selections {
  const stillPending = new Set(students.map((s) => s.studentId));
  const next = new Map<number, Mark>();
  for (const [id, mark] of selections) if (stillPending.has(id)) next.set(id, mark);
  return next;
}

/** Entries for the API: only explicitly selected students, in list order, each with an explicit status. */
export function buildEntries(students: readonly PendingStudentDto[], selections: Selections): BulkMarkEntry[] {
  const entries: BulkMarkEntry[] = [];
  for (const student of students) {
    const mark = selections.get(student.studentId);
    if (mark) entries.push({ studentId: student.studentId, isPresent: mark === 'present' });
  }
  return entries;
}

/** "2026-12-18T00:00:00" -> "Fri, 18 Dec 2026" without any time-zone shifting (the date is already hostel-local). */
export function formatLocalDate(isoDate: string): string {
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(isoDate);
  if (!match) return isoDate;
  const [, y, m, d] = match;
  return new Date(Number(y), Number(m) - 1, Number(d)).toLocaleDateString('en-IN', {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  });
}

/** Why a branch cannot be chosen for marking, if it cannot (the backend still decides). */
export function branchUnavailableReason(branch: { isActive: boolean; hostelId: number | null }): string | null {
  if (!branch.isActive) return 'inactive';
  if (branch.hostelId === null) return 'no hostel linked';
  return null;
}
