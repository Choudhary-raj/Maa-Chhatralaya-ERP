import { describe, expect, it } from 'vitest';
import { ERP_MODULES, isModuleVisible, visibleModules } from './modules';
import { BACKEND_PERMISSION_CODES } from './permissionCodes';

const set = (...codes: string[]) => new Set(codes);

describe('ERP module registry', () => {
  it('only references permission codes that exist in the backend (no invented permissions)', () => {
    for (const module of ERP_MODULES) {
      expect(module.requires.length).toBeGreaterThan(0);
      for (const code of module.requires) expect(BACKEND_PERMISSION_CODES).toContain(code);
    }
  });

  it('lists only implemented modules (currently Bulk Attendance and Students)', () => {
    expect(ERP_MODULES.map((m) => m.id)).toEqual(['bulk_attendance', 'students']);
  });

  it('denies by default: empty requirements, unknown grants and missing grants are all hidden', () => {
    expect(isModuleVisible({ requires: [] }, set('attendance.mark'))).toBe(false);
    expect(isModuleVisible({ requires: ['attendance.mark'] }, set())).toBe(false);
    expect(isModuleVisible({ requires: ['attendance.mark'] }, set('made.up.permission', 'attendance.correct'))).toBe(false);
    expect(isModuleVisible({ requires: ['attendance.mark'] }, set('attendance.mark'))).toBe(true);
  });

  it('shows Students only with the backend student.view grant, whatever the role name suggests', () => {
    const studentsOnly = visibleModules(set('student.view')).map((m) => m.id);
    expect(studentsOnly).toEqual(['students']);
    expect(visibleModules(set('attendance.mark', 'student.view')).map((m) => m.id)).toEqual(['bulk_attendance', 'students']);
    expect(visibleModules(set('attendance.mark', 'staff.view', 'attendance.view')).map((m) => m.id)).toEqual(['bulk_attendance']);
    expect(visibleModules(set('student.view.all', 'students.view', 'STUDENT'))).toEqual([]);
  });

  it('requires ALL listed permissions', () => {
    const module = { requires: ['attendance.mark', 'staff.view'] as const };
    expect(isModuleVisible(module, set('attendance.mark'))).toBe(false);
    expect(isModuleVisible(module, set('attendance.mark', 'staff.view'))).toBe(true);
  });

  it('shows Bulk Attendance to admin-like and warden-like grants but not to accountant-like or empty grants', () => {
    const admin = set('attendance.correct', 'attendance.correction.view', 'attendance.mark', 'finance.balance-transfer', 'finance.reporting.read', 'rbac.roles.manage', 'staff.view');
    const warden = set('attendance.mark');
    const accountant = set('finance.reporting.read');
    expect(visibleModules(admin).map((m) => m.id)).toEqual(['bulk_attendance']);
    expect(visibleModules(warden).map((m) => m.id)).toEqual(['bulk_attendance']);
    expect(visibleModules(accountant)).toEqual([]);
    expect(visibleModules(set())).toEqual([]);
  });
});
