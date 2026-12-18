import type { ReactNode } from 'react';
import { BulkAttendancePage } from '../../modules/attendance/BulkAttendancePage';
import { StudentsPage } from '../../modules/students/StudentsPage';
import type { BackendPermissionCode } from './permissionCodes';

export type ErpModuleId = 'bulk_attendance' | 'students';

/**
 * A GENUINELY IMPLEMENTED ERP module (a real screen on a real API). Only such modules belong here: the
 * prototype's mock modules live in the sandbox and are never listed in the real shell.
 */
export interface ErpModule {
  id: ErpModuleId;
  label: string;
  description: string;
  /** The user needs ALL of these backend permissions to see the module. An empty list means nobody (deny by default). */
  requires: readonly BackendPermissionCode[];
  render: () => ReactNode;
}

export const ERP_MODULES: readonly ErpModule[] = [
  {
    id: 'bulk_attendance',
    label: 'Bulk Attendance',
    description: "Mark today's attendance for a branch's pending students.",
    requires: ['attendance.mark'],
    render: () => <BulkAttendancePage />,
  },
  {
    id: 'students',
    label: 'Students',
    description: 'Search and browse the organisation\'s students by name, code, branch and status.',
    requires: ['student.view'],
    render: () => <StudentsPage />,
  },
];

/**
 * Visibility only. Unknown, missing or empty requirements are denied, and a code the user was not granted is
 * denied. This hides navigation; it is NOT authorization: the backend decides on every request.
 */
export function isModuleVisible(module: Pick<ErpModule, 'requires'>, granted: ReadonlySet<string>): boolean {
  if (module.requires.length === 0) return false;
  return module.requires.every((code) => granted.has(code));
}

export function visibleModules(granted: ReadonlySet<string>, modules: readonly ErpModule[] = ERP_MODULES): ErpModule[] {
  return modules.filter((module) => isModuleVisible(module, granted));
}
