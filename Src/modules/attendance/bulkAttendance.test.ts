import { describe, expect, it } from 'vitest';
import type { PendingStudentDto } from '../../core/api';
import {
  MAX_BATCH,
  branchUnavailableReason,
  buildEntries,
  countSelections,
  formatLocalDate,
  markAllPresent,
  pruneSelections,
  toggleMark,
  type Selections,
} from './bulkAttendance';

const students = (n: number): PendingStudentDto[] =>
  Array.from({ length: n }, (_, i) => ({ studentId: i + 1, studentCode: `S${i + 1}`, fullName: `Student ${i + 1}`, roomId: null, bedId: null }));

describe('selection logic', () => {
  it('starts empty: nothing is auto-selected, in particular never Absent', () => {
    expect(countSelections(new Map())).toEqual({ present: 0, absent: 0, total: 0 });
    expect(buildEntries(students(3), new Map())).toEqual([]);
  });

  it('counts present and absent and toggles a mark off when chosen twice', () => {
    let s: Selections = new Map();
    s = toggleMark(s, 1, 'present');
    s = toggleMark(s, 2, 'absent');
    s = toggleMark(s, 3, 'absent');
    expect(countSelections(s)).toEqual({ present: 1, absent: 2, total: 3 });
    s = toggleMark(s, 3, 'absent');
    expect(countSelections(s)).toEqual({ present: 1, absent: 1, total: 2 });
    s = toggleMark(s, 2, 'present'); // switch
    expect(countSelections(s)).toEqual({ present: 2, absent: 0, total: 2 });
  });

  it('builds entries only for selected students, in list order, with an explicit boolean', () => {
    let s: Selections = new Map();
    s = toggleMark(s, 3, 'absent');
    s = toggleMark(s, 1, 'present');
    expect(buildEntries(students(4), s)).toEqual([
      { studentId: 1, isPresent: true },
      { studentId: 3, isPresent: false },
    ]);
  });

  it('mark-all-present never overwrites Absent and respects the 500 cap', () => {
    const base = toggleMark(new Map(), 2, 'absent');
    const all = markAllPresent(students(600), base);
    expect(all.get(2)).toBe('absent');
    expect(countSelections(all).total).toBe(MAX_BATCH);
    expect(countSelections(all).absent).toBe(1);
  });

  it('prunes selections of students that are no longer pending', () => {
    let s: Selections = new Map();
    s = toggleMark(s, 1, 'present');
    s = toggleMark(s, 9, 'absent');
    expect([...pruneSelections(s, students(3)).keys()]).toEqual([1]);
  });
});

describe('formatting and branch availability', () => {
  it('formats the hostel-local date without time-zone shifting', () => {
    expect(formatLocalDate('2026-12-18T00:00:00')).toMatch(/18 Dec,? 2026/);
    expect(formatLocalDate('2026-01-01T00:00:00')).toMatch(/1 Jan,? 2026/);
    expect(formatLocalDate('garbage')).toBe('garbage');
  });

  it('explains unavailable branches', () => {
    expect(branchUnavailableReason({ isActive: false, hostelId: 1 })).toBe('inactive');
    expect(branchUnavailableReason({ isActive: true, hostelId: null })).toBe('no hostel linked');
    expect(branchUnavailableReason({ isActive: true, hostelId: 1 })).toBeNull();
  });
});
